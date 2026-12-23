using System.IO;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailListTests
{
    [Fact]
    public void Reset_and_ordered_follow_page_identity_and_renumber_after_a_move()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var thumbs = new ThumbnailList();
                thumbs.Reset(session);
                Assert.Equal(3, thumbs.Count);
                var ordered = thumbs.Ordered(session);
                Assert.Equal(1, ordered[0].Identity);
                Assert.Equal(2, ordered[1].Identity);
                Assert.Equal(3, ordered[2].Identity);
                Assert.Equal(1, ordered[0].Number);
                Assert.Equal(2, ordered[1].Number);
                Assert.Equal(3, ordered[2].Number);

                Assert.True(session.MovePage(2, 0));
                ordered = thumbs.Ordered(session);
                Assert.Equal(3, ordered[0].Identity);
                Assert.Equal(1, ordered[1].Identity);
                Assert.Equal(2, ordered[2].Identity);
                Assert.Equal(1, ordered[0].Number);
                Assert.Equal(2, ordered[1].Number);
                Assert.Equal(3, ordered[2].Number);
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
    public void Ensure_keeps_existing_thumbnails_and_adds_inserted_identities()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .Save(extra);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _), 10000);
                Assert.True(session.Thumbnails.TryGet(1, out var first));
                var thumbs = new ThumbnailList();
                thumbs.Reset(session);
                thumbs.Apply(1, first);
                var kept = thumbs.Ordered(session)[0];
                Assert.Same(first, kept.Image);

                Assert.True(ViewerTestHost.Await(session.InsertPagesAsync(extra, 1)));
                thumbs.Ensure(session);
                var ordered = thumbs.Ordered(session);
                Assert.Equal(3, ordered.Length);
                Assert.Same(kept, ordered[0]);
                Assert.Equal(1, ordered[0].Identity);
                Assert.Equal(3, ordered[1].Identity);
                Assert.Equal(2, ordered[2].Identity);
                Assert.Equal(1, ordered[0].Number);
                Assert.Equal(2, ordered[1].Number);
                Assert.Equal(3, ordered[2].Number);
                Assert.Same(first, ordered[0].Image);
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
}
