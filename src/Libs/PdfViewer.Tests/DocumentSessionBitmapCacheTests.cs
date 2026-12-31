using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentSessionBitmapCacheTests
{
    [Fact]
    public void Clip_render_matches_a_standalone_bitmap_of_the_session_bytes()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Cache", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Page(1).IsRendered);
                AssertClipMatches(session);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Clip_render_matches_new_bytes_after_insert()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(path);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(extra);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(ViewerTestHost.Await(session.InsertPagesAsync(extra, 1)));
                Assert.Equal(2, session.PageCount);
                AssertClipMatches(session);
                ViewerTestHost.Await(session.EnsureSizeAsync(2));
                var inserted = ViewerTestHost.Await(session.EnsureClipAsync(2, new Rect(session.PageSize(2)), BitmapDpi.Default));
                var expected = PageBitmap.Render(session.RequirePdf(), 2, BitmapDpi.Default);
                Assert.Equal(expected.Image.PixelWidth, inserted.Image.PixelWidth);
                Assert.Equal(expected.Image.PixelHeight, inserted.Image.PixelHeight);
                Assert.Equal(Pixels(expected.Image), Pixels(inserted.Image));
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(extra))
            {
                File.Delete(extra);
            }
        }
    }

    [Fact]
    public void Clip_render_matches_new_bytes_after_save()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Save", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                ViewerTestHost.Await(session.SaveAsync());
                AssertClipMatches(session);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Trim_releases_the_cached_pdfium_page_and_the_page_re_renders()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 10; page++)
            {
                builder.AddPage(content => content.AddText("Page " + page, 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                if (session.VectorMode)
                {
                    session.ToggleVectorMode();
                }

                Assert.False(session.VectorMode);
                for (var page = 1; page <= 10; page++)
                {
                    ViewerTestHost.Await(session.EnsureSizeAsync(page));
                    ViewerTestHost.Await(session.EnsureRenderedAsync(page));
                    Assert.True(session.Page(page).IsRendered);
                }

                Assert.True(session.Pages.Count <= 8);
                var trimmed = 0;
                for (var page = 1; page <= 10; page++)
                {
                    if (!session.Pages.ContainsKey(page))
                    {
                        trimmed = page;
                        break;
                    }
                }

                Assert.True(trimmed >= 1, "Surface eviction did not release a page.");
                var loads = new List<double>();
                PageBitmap.StepSink = (step, milliseconds) =>
                {
                    if (step == "FPDF_LoadPage")
                    {
                        loads.Add(milliseconds);
                    }
                };
                try
                {
                    ViewerTestHost.Await(session.EnsureSizeAsync(trimmed));
                    var size = session.PageSize(trimmed);
                    var clip = ViewerTestHost.Await(session.EnsureClipAsync(trimmed, new Rect(size), BitmapDpi.Default));
                    var expected = PageBitmap.Render(session.RequirePdf(), trimmed, BitmapDpi.Default);
                    Assert.Equal(expected.Image.PixelWidth, clip.Image.PixelWidth);
                    Assert.Equal(expected.Image.PixelHeight, clip.Image.PixelHeight);
                    Assert.Equal(Pixels(expected.Image), Pixels(clip.Image));
                }
                finally
                {
                    PageBitmap.StepSink = null;
                }

                Assert.Contains(loads, milliseconds => milliseconds > 0);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Dispose_releases_the_session_so_clip_render_cannot_run()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Dispose", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = DocumentPaneTabs.LaidOutPane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                session.Dispose();
                Assert.Throws<ObjectDisposedException>(() => session.RequirePdf());
                Assert.Throws<ObjectDisposedException>(() => ViewerTestHost.Await(session.EnsureClipAsync(1, new Rect(0, 0, 816, 1056), BitmapDpi.Default)));
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void AssertClipMatches(DocumentSession session)
    {
        var size = session.PageSize(1);
        var clip = ViewerTestHost.Await(session.EnsureClipAsync(1, new Rect(size), BitmapDpi.Default));
        var expected = PageBitmap.Render(session.RequirePdf(), 1, BitmapDpi.Default);
        Assert.Equal(expected.Image.PixelWidth, clip.Image.PixelWidth);
        Assert.Equal(expected.Image.PixelHeight, clip.Image.PixelHeight);
        Assert.Equal(Pixels(expected.Image), Pixels(clip.Image));
    }

    private static byte[] Pixels(BitmapSource image)
    {
        var converted = image.Format == PixelFormats.Bgra32
            ? image
            : new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return pixels;
    }
}
