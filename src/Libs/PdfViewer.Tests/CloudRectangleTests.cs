using System.IO;
using System.Windows;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CloudRectangleTests
{
    [Fact]
    public void Rectangle_mode_drag_commits_a_four_vertex_cloud_that_still_edits()
    {
        WithPage((surface, storePath) =>
        {
            var defaults = Defaults(storePath);
            ViewerTestHost.Await(defaults.SetRectangleAsync(true));
            Assert.True(Defaults(storePath).Rectangle);
            surface.Attach(new CloudTool(surface.Layer, surface.Overlay, defaults));

            var origin = new Point(40, 50);
            var corner = new Point(160, 140);
            surface.PointerDown(origin);
            Assert.True(surface.Pending);
            Assert.Empty(surface.Layer.Items);
            surface.PointerMove(new Point(100, 90));
            Assert.Empty(surface.Layer.Items);
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerUp(corner);

            var cloud = Assert.IsType<CloudMarkup>(Assert.Single(surface.Layer.Items));
            Assert.Equal(4, cloud.Vertices.Count);
            Assert.Equal(new Point(40, 50), cloud.Vertices[0]);
            Assert.Equal(new Point(160, 50), cloud.Vertices[1]);
            Assert.Equal(new Point(160, 140), cloud.Vertices[2]);
            Assert.Equal(new Point(40, 140), cloud.Vertices[3]);
            Assert.Equal(SurfaceStroke.FallbackColor, cloud.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, cloud.Thickness);
            Assert.Same(cloud, surface.Selected);
            Assert.False(surface.Pending);
            Assert.Empty(surface.Overlay.Children);
            Assert.True(cloud.HitTest(new Point(100, 90)));
            Assert.True(cloud.HitsHandle(origin));

            surface.Stop();
            var delta = new Vector(12, 8);
            var inside = new Point(100, 90);
            surface.PointerDown(inside);
            surface.PointerMove(inside + delta);
            surface.PointerUp(inside + delta);
            Assert.Equal(origin + delta, cloud.Vertices[0]);
            Assert.Equal(new Point(160, 50) + delta, cloud.Vertices[1]);
            Assert.Equal(corner + delta, cloud.Vertices[2]);
            Assert.Equal(new Point(40, 140) + delta, cloud.Vertices[3]);

            var vertex = cloud.Vertices[1];
            var moved = vertex + new Vector(-8, 16);
            surface.PointerDown(vertex);
            surface.PointerMove(moved);
            surface.PointerUp(moved);
            Assert.Equal(moved, cloud.Vertices[1]);
            Assert.Same(cloud, surface.Selected);

            var scallop = cloud.Scallop;
            surface.UpdateScallop(cloud, scallop + 4);
            Assert.Equal(scallop + 4, cloud.Scallop);
            surface.UpdateInvert(cloud, true);
            Assert.True(cloud.Invert);
        });
    }

    [Fact]
    public void Rectangle_mode_discards_a_short_drag_and_freeform_stays_when_the_toggle_is_off()
    {
        WithPage((surface, storePath) =>
        {
            var defaults = Defaults(storePath);
            ViewerTestHost.Await(defaults.SetRectangleAsync(true));
            surface.Attach(new CloudTool(surface.Layer, surface.Overlay, defaults));
            surface.PointerDown(new Point(40, 40));
            surface.PointerMove(new Point(40.2, 40.2));
            surface.PointerUp(new Point(40.2, 40.2));
            Assert.Empty(surface.Layer.Items);
            Assert.False(surface.Pending);
            Assert.Empty(surface.Overlay.Children);

            ViewerTestHost.Await(defaults.SetRectangleAsync(false));
            var first = new Point(40, 40);
            var second = new Point(160, 40);
            var third = new Point(100, 140);
            surface.PointerDown(first);
            surface.PointerUp(first);
            Assert.True(surface.Pending);
            surface.PointerMove(new Point(90, 50));
            Assert.Empty(surface.Layer.Items);
            Assert.NotEmpty(surface.Overlay.Children);
            surface.PointerDown(second);
            surface.PointerUp(second);
            surface.PointerDown(third);
            surface.PointerUp(third);
            surface.PointerDown(first);
            surface.PointerUp(first);

            var cloud = Assert.IsType<CloudMarkup>(Assert.Single(surface.Layer.Items));
            Assert.Equal(3, cloud.Vertices.Count);
            Assert.Equal(first, cloud.Vertices[0]);
            Assert.Equal(second, cloud.Vertices[1]);
            Assert.Equal(third, cloud.Vertices[2]);
            Assert.False(surface.Pending);
        });
    }

    private static void WithPage(Action<PageSurface, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-cloud-rectangle-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                body(session.Pages[1], storePath);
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

    private static SurfaceToolDefaults Defaults(string storePath)
    {
        return ViewerTestHost.Await(SurfaceToolDefaults.OpenAsync(new UIPersistence(storePath), SurfaceToolKind.Cloud));
    }
}
