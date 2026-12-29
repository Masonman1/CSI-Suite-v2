using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Structure;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CropGestureTests
{
    [Fact]
    public void Rectangle_stays_adjustable_until_enter_rewrites_mediabox_and_cropbox()
    {
        WithPage((session, surface) =>
        {
            byte[]? rewritten = null;
            surface.Attach(new CropTool(surface.Overlay, crop =>
            {
                rewritten = PdfCropRewrite.Rewrite(session.RequirePdf(), 1, crop);
            }));

            var origin = Dip(80, 680);
            var corner = Dip(220, 740);
            surface.PointerDown(origin);
            surface.PointerMove(Dip(140, 700));
            Assert.True(surface.Pending);
            Assert.False(surface.CanFinish);
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerUp(corner);

            Assert.True(surface.Pending);
            Assert.True(surface.CanFinish);
            Assert.NotEmpty(surface.Overlay.Children);
            Assert.Null(rewritten);

            var box = DipBox(origin, corner);
            var inside = new Point(box.Left + (box.Width / 2), box.Top + (box.Height / 2));
            var moved = inside + new Vector(12, 8);
            surface.PointerDown(inside);
            surface.PointerMove(moved);
            surface.PointerUp(moved);
            box = Rect.Offset(box, moved - inside);
            Assert.True(surface.Pending);
            Assert.True(surface.CanFinish);
            Assert.Null(rewritten);
            Assert.NotEmpty(surface.Overlay.Children);

            var handle = box.BottomRight;
            var resizedHandle = handle + new Vector(10, 6);
            surface.PointerDown(handle);
            surface.PointerMove(resizedHandle);
            surface.PointerUp(resizedHandle);
            box = new Rect(box.TopLeft, resizedHandle);
            Assert.True(surface.Pending);
            Assert.Null(rewritten);

            Assert.True(surface.Finish());
            Assert.False(surface.Pending);
            Assert.Empty(surface.Overlay.Children);
            Assert.NotNull(rewritten);
            AssertCrop(rewritten, "Keep", "Drop", box);
        });
    }

    [Fact]
    public void Rectangle_escape_cancels_the_crop()
    {
        WithPage((session, surface) =>
        {
            byte[]? rewritten = null;
            surface.Attach(new CropTool(surface.Overlay, crop =>
            {
                rewritten = PdfCropRewrite.Rewrite(session.RequirePdf(), 1, crop);
            }));

            surface.PointerDown(Dip(80, 680));
            surface.PointerMove(Dip(140, 700));
            Assert.True(surface.Pending);
            Assert.False(surface.CanFinish);
            surface.PointerUp(Dip(220, 740));
            Assert.True(surface.Pending);
            Assert.True(surface.CanFinish);
            Assert.True(surface.Cancel());
            Assert.False(surface.Pending);
            Assert.Null(rewritten);
            Assert.Empty(surface.Overlay.Children);
        });
    }

    [Fact]
    public void Standalone_host_opens_the_rewritten_crop_in_a_new_tab()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-crop-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WriteSample(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(
                    new UIPersistence(storePath),
                    new WindowPlacement(),
                    new StampLibrary(Path.Combine(Path.GetDirectoryName(storePath)!, "stamps")));
                window.Show();
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session?.PageCount == 1 && window.Session.Pages.ContainsKey(1), 10000);
                    var crop = Assert.IsType<Button>(window.FindName("CropButton"));
                    crop.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => window.Session?.Pages[1].Tool is CropTool, 10000);

                    var surface = window.Session!.Pages[1];
                    surface.PointerDown(Dip(80, 680));
                    surface.PointerMove(Dip(140, 710));
                    surface.PointerUp(Dip(220, 740));
                    Assert.True(surface.Pending);
                    Assert.True(surface.CanFinish);
                    Assert.NotNull(window.Session!.Path);
                    Assert.True(surface.Finish());
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.Path is null && opened.PageCount == 1, 10000);

                    var cropped = window.Session!;
                    Assert.Null(cropped.Path);
                    Assert.Equal(1, cropped.PageCount);
                    using var document = PdfDocument.Load(new MemoryStream(cropped.RequirePdf()), leaveOpen: false);
                    Assert.Equal(1, document.PageCount);
                    var media = document.GetPage(0)!.GetMediaBox();
                    var cropBox = document.GetPage(0)!.GetCropBox();
                    Assert.Equal(PdfUnits.ToPoints(Dip(220, 740).X - Dip(80, 680).X), media.Width, 1);
                    Assert.Equal(PdfUnits.ToPoints(Dip(80, 680).Y - Dip(220, 740).Y), media.Height, 1);
                    Assert.Equal(media.X1, cropBox.X1, 1);
                    Assert.Equal(media.Y1, cropBox.Y1, 1);
                    Assert.Equal(media.X2, cropBox.X2, 1);
                    Assert.Equal(media.Y2, cropBox.Y2, 1);
                    Assert.Contains("Keep", document.GetPage(0)!.ExtractText());
                    Assert.DoesNotContain("Drop", document.GetPage(0)!.ExtractText());
                    Assert.Equal(2, ContentStreamCount(cropped.RequirePdf()));
                    Assert.Equal(0, media.X1, 1);
                    Assert.Equal(0, media.Y1, 1);
                    AssertNoOutsideObject(cropped.RequirePdf(), media.Width, media.Height);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static void AssertCrop(byte[] rewritten, string kept, string dropped, Rect crop)
    {
        using var document = PdfDocument.Load(new MemoryStream(rewritten), leaveOpen: false);
        Assert.Equal(1, document.PageCount);
        var page = document.GetPage(0)!;
        var media = page.GetMediaBox();
        var cropBox = page.GetCropBox();
        Assert.Equal(0, media.X1, 1);
        Assert.Equal(0, media.Y1, 1);
        Assert.Equal(PdfUnits.ToPoints(crop.Width), media.X2, 1);
        Assert.Equal(PdfUnits.ToPoints(crop.Height), media.Y2, 1);
        Assert.Equal(PdfUnits.ToPoints(crop.Width), media.Width, 1);
        Assert.Equal(PdfUnits.ToPoints(crop.Height), media.Height, 1);
        Assert.Equal(media.X1, cropBox.X1, 1);
        Assert.Equal(media.Y1, cropBox.Y1, 1);
        Assert.Equal(media.X2, cropBox.X2, 1);
        Assert.Equal(media.Y2, cropBox.Y2, 1);
        Assert.Equal(2, ContentStreamCount(rewritten));
        var text = page.ExtractText();
        Assert.Contains(kept, text);
        Assert.DoesNotContain(dropped, text);
        var (_, fragments) = page.ExtractTextWithFragments();
        var fragment = Assert.Single(fragments, item => item.Text.Contains(kept, StringComparison.Ordinal));
        Assert.InRange(fragment.X, 0, media.Width);
        Assert.InRange(fragment.Y, 0, media.Height);
        AssertNoOutsideObject(rewritten, media.Width, media.Height);
    }

    private static int ContentStreamCount(byte[] pdf)
    {
        return RewrittenPdfPage.ContentRefs(pdf).Count;
    }

    private static void AssertNoOutsideObject(byte[] pdf, double width, double height)
    {
        foreach (var bounds in RewrittenPdfPage.ObjectBounds(pdf))
        {
            Assert.InRange(bounds.Left, -1, width + 1);
            Assert.InRange(bounds.Bottom, -1, height + 1);
            Assert.InRange(bounds.Right, -1, width + 1);
            Assert.InRange(bounds.Top, -1, height + 1);
        }
    }

    private static void WithPage(Action<DocumentSession, PageSurface> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            WriteSample(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                body(session, session.Pages[1]);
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

    private static void WriteSample(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(page =>
            {
                page.AddText("Keep", 100, 700, "Helvetica", 12);
                page.AddText("Drop", 400, 200, "Helvetica", 12);
            })
            .Save(path);
    }

    private static Point Dip(double pdfX, double pdfY)
    {
        const double PageHeight = 792;
        return new Point(PdfUnits.ToDips(pdfX), PdfUnits.ToDips(PageHeight - pdfY));
    }

    private static Rect DipBox(Point origin, Point corner)
    {
        return new Rect(origin, corner);
    }
}
