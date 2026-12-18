using System.IO;
using System.Windows;
using System.Windows.Media;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class SurfaceTests
{
    [Fact]
    public void New_surface_types_construct()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var session = new DocumentSession();
            var page = new PageSurface();
            var layer = new MarkupLayer();
            Assert.Null(session.Path);
            Assert.Empty(session.Pages);
            Assert.Empty(session.Bookmarks);
            Assert.Empty(session.Markup.Items);
            Assert.NotNull(page.Content);
            Assert.Empty(page.Content.Children);
            Assert.NotNull(page.Markup);
            Assert.Empty(page.Markup.Children);
            Assert.NotNull(page.Overlay);
            Assert.Empty(page.Overlay.Children);
            Assert.Equal(Transform.Identity, page.Transform);
            Assert.Null(layer.HitTest(new Point(0, 0)));
            session.Save();
        });
    }

    [Fact]
    public void Load_creates_one_rendered_surface_per_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .AddBookmark("Chapter", 0)
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                session.Load(path);
                AssertLoaded(session, path);
                session.Save();

                session.Load(ViewerTestHost.SamplePath);
                AssertLoaded(session, ViewerTestHost.SamplePath);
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

    private static void AssertLoaded(DocumentSession session, string path)
    {
        using var renderer = new PdfPageRenderer();
        renderer.Load(path);
        Assert.Equal(path, session.Path);
        Assert.Equal(renderer.PageCount, session.Pages.Count);
        Assert.Equal(renderer.Bookmarks.Count, session.Bookmarks.Count);
        for (var index = 0; index < renderer.Bookmarks.Count; index++)
        {
            Assert.Equal(renderer.Bookmarks[index].Title, session.Bookmarks[index].Title);
            Assert.Equal(renderer.Bookmarks[index].Page, session.Bookmarks[index].Page);
            Assert.Equal(renderer.Bookmarks[index].Children.Count, session.Bookmarks[index].Children.Count);
        }

        for (var number = 1; number <= renderer.PageCount; number++)
        {
            var surface = session.Pages[number];
            Assert.NotEmpty(surface.Content.Children);
            Assert.False(surface.Content.Bounds.IsEmpty);
            Assert.Empty(surface.Markup.Children);
            Assert.Empty(surface.Overlay.Children);
            Assert.Equal(Transform.Identity, surface.Transform);
        }

        Assert.Empty(session.Markup.Items);
    }
}
