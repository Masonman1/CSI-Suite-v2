using System.IO;
using System.Windows;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PageInsertTests
{
    [Fact]
    public void Session_insert_keeps_identity_view_state_and_bookmark_content()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddBookmark("Two", 1)
                .Save(path);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Four", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Five", 72, 520, "Helvetica", 12))
                .AddBookmark("Four", 0)
                .Save(extra);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(1, out _) && session.Thumbnails.TryGet(2, out _), 10000);
                Assert.True(session.Thumbnails.TryGet(1, out var first));
                var state = new PageViewState(2, 1.5, new Point(10, 20));
                session.Views.Write(state);
                Assert.True(ViewerTestHost.Await(session.InsertPagesAsync(extra, 1)));
                Assert.Equal(5, session.PageCount);
                Assert.Equal(1, session.IdentityAt(0));
                Assert.Equal(4, session.IdentityAt(1));
                Assert.Equal(5, session.IdentityAt(2));
                Assert.Equal(2, session.IdentityAt(3));
                Assert.Equal(3, session.IdentityAt(4));
                Assert.Equal(3, session.IndexOf(2));
                Assert.True(session.Views.TryGet(2, out var saved));
                Assert.Equal(state, saved);
                Assert.True(session.Thumbnails.TryGet(1, out var kept));
                Assert.Same(first, kept);
                Assert.Equal(2, session.Bookmarks.Count);
                Assert.Equal("Four", session.Bookmarks[0].Title);
                Assert.Equal(2, session.Bookmarks[0].Page);
                Assert.Equal(4, session.IdentityAt(session.Bookmarks[0].Page!.Value - 1));
                Assert.Equal("Two", session.Bookmarks[1].Title);
                Assert.Equal(4, session.Bookmarks[1].Page);
                Assert.Equal(2, session.IdentityAt(session.Bookmarks[1].Page!.Value - 1));
                ViewerTestHost.Until(() => session.Thumbnails.TryGet(4, out _) && session.Thumbnails.TryGet(5, out _), 10000);
                ViewerTestHost.Await(session.EnsureRenderedAsync(4));
                Assert.True(session.Page(4).IsRendered);
                ViewerTestHost.Await(session.SaveAsync());

                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                Assert.Equal(5, loaded.PageCount);
                Assert.Equal(4, loaded.Bookmarks[0].Page);
                Assert.Equal(2, loaded.Bookmarks[1].Page);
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
    public void Insert_at_the_start_places_imported_bookmarks_first()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddBookmark("One", 0)
                .Save(path);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddBookmark("Two", 0)
                .Save(extra);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.True(ViewerTestHost.Await(session.InsertPagesAsync(extra, 0)));
                Assert.Equal(2, session.IdentityAt(0));
                Assert.Equal(1, session.IdentityAt(1));
                Assert.Equal("Two", session.Bookmarks[0].Title);
                Assert.Equal(1, session.Bookmarks[0].Page);
                Assert.Equal("One", session.Bookmarks[1].Title);
                Assert.Equal(2, session.Bookmarks[1].Page);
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
