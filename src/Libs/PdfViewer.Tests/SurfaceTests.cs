using System.Windows;
using System.Windows.Media;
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
            var session = new DocumentSession();
            var page = new PageSurface();
            var layer = new MarkupLayer();
            Assert.Null(session.Path);
            Assert.Empty(session.Pages);
            Assert.Empty(session.Bookmarks);
            Assert.Empty(session.Markup.Items);
            Assert.NotNull(page.Content);
            Assert.NotNull(page.Markup);
            Assert.NotNull(page.Overlay);
            Assert.Equal(Transform.Identity, page.Transform);
            Assert.Null(layer.HitTest(new Point(0, 0)));
            session.Load("document.pdf");
            session.Save();
            Assert.Equal("document.pdf", session.Path);
            Assert.Empty(session.Pages);
            Assert.Empty(session.Bookmarks);
        });
    }
}
