using System.IO;
using PdfLibrary.Builder;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PageOrderTests
{
    [Fact]
    public void Move_reorders_identities_and_same_index_or_single_page_is_a_noop()
    {
        var order = new PageOrder();
        order.Reset(4);
        Assert.Equal(new[] { 1, 2, 3, 4 }, Identities(order));
        Assert.True(order.Move(0, 3));
        Assert.Equal(new[] { 2, 3, 1, 4 }, Identities(order));
        Assert.True(order.Move(3, 0));
        Assert.Equal(new[] { 4, 2, 3, 1 }, Identities(order));
        Assert.False(order.Move(1, 1));
        Assert.False(order.Move(1, 2));
        Assert.Equal(new[] { 4, 2, 3, 1 }, Identities(order));

        order.Reset(1);
        Assert.False(order.Move(0, 0));
        Assert.False(order.Move(0, 1));
        Assert.Equal(1, order.IdentityAt(0));
    }

    [Fact]
    public void Insert_adds_new_identities_at_the_insertion_index()
    {
        var order = new PageOrder();
        order.Reset(3);
        order.Insert(1, 2);
        Assert.Equal(new[] { 1, 4, 5, 2, 3 }, Identities(order));
        order.Insert(0, 1);
        Assert.Equal(new[] { 6, 1, 4, 5, 2, 3 }, Identities(order));
        order.Insert(order.Count, 1);
        Assert.Equal(new[] { 6, 1, 4, 5, 2, 3, 7 }, Identities(order));
    }

    [Fact]
    public void Session_move_keeps_page_identity()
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
                Assert.Equal(1, session.IdentityAt(0));
                Assert.Equal(2, session.IdentityAt(1));
                Assert.Equal(3, session.IdentityAt(2));
                Assert.True(session.MovePage(2, 0));
                Assert.Equal(3, session.IdentityAt(0));
                Assert.Equal(1, session.IdentityAt(1));
                Assert.Equal(2, session.IdentityAt(2));
                Assert.Equal(2, session.IndexOf(2));
                Assert.False(session.MovePage(1, 1));
                Assert.Equal(3, session.IdentityAt(0));
                var surface = session.Page(2);
                Assert.Same(surface, session.Page(2));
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
    public void Session_move_keeps_bookmark_destinations_on_the_same_content()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddBookmark("Two", 1)
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.Equal(2, session.Bookmarks[0].Page);
                Assert.True(session.MovePage(2, 0));
                Assert.Equal(3, session.IdentityAt(0));
                Assert.Equal(1, session.IdentityAt(1));
                Assert.Equal(2, session.IdentityAt(2));
                Assert.Equal(3, session.Bookmarks[0].Page);
                Assert.Equal(2, session.IdentityAt(session.Bookmarks[0].Page!.Value - 1));
                ViewerTestHost.Await(session.SaveAsync());

                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                Assert.Equal(3, loaded.Bookmarks[0].Page);
                Assert.Equal(1, loaded.IdentityAt(0));
                Assert.Equal(2, loaded.IdentityAt(1));
                Assert.Equal(3, loaded.IdentityAt(2));
                Assert.Equal("Two", Assert.Single(ViewerTestHost.Await(loaded.FragmentsAsync(3))).Text);
                Assert.Equal("Three", Assert.Single(ViewerTestHost.Await(loaded.FragmentsAsync(1))).Text);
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

    private static int[] Identities(PageOrder order)
    {
        var identities = new int[order.Count];
        for (var index = 0; index < order.Count; index++)
        {
            identities[index] = order.IdentityAt(index);
        }

        return identities;
    }
}
