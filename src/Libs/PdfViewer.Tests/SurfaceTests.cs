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
            var layer = new MarkupLayer();
            var page = new PageSurface(layer);
            Assert.Null(session.Path);
            Assert.Empty(session.Pages);
            Assert.Empty(session.Bookmarks);
            Assert.Empty(session.Markup.Items);
            Assert.NotNull(page.Content);
            Assert.Empty(page.Content.Children);
            Assert.Same(layer.Drawing, page.Markup);
            Assert.Empty(page.Markup.Children);
            Assert.NotNull(page.Overlay);
            Assert.Empty(page.Overlay.Children);
            Assert.NotNull(page.Adorners);
            Assert.Empty(page.Adorners.Children);
            Assert.Null(page.Selected);
            Assert.Equal(Transform.Identity, page.Transform);
            Assert.Null(layer.HitTest(new Point(0, 0)));
            session.Save();
        });
    }

    [Fact]
    public void Zoom_and_pan_update_transform_without_rebuilding_content()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                session.Load(path);
                var surface = session.Pages[1];
                Assert.NotEmpty(surface.Content.Children);
                Assert.Same(session.Markup.Drawing, surface.Markup);
                var content = surface.Content;
                surface.SetZoom(2);
                surface.Pan(12, 24);
                var matrix = surface.Transform.Value;
                Assert.Equal(2, matrix.M11);
                Assert.Equal(2, matrix.M22);
                Assert.Equal(12, matrix.OffsetX);
                Assert.Equal(24, matrix.OffsetY);
                Assert.Same(content, surface.Content);
                Assert.Same(session.Markup.Drawing, surface.Markup);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.Adorners.Children);
                Assert.Null(surface.Selected);
                Assert.Null(session.Markup.HitTest(new Point(1, 1)));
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
    public void Rectangle_tool_adds_one_markup_and_hit_tests_inside_its_bounds()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                session.Load(path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                var start = new Point(40, 50);
                var end = new Point(140, 180);
                surface.Attach(new RectangleTool(layer, surface.Overlay));
                surface.PointerDown(start);
                surface.PointerMove(new Point(90, 100));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(end);

                var markup = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                Assert.Equal(new Rect(start, end), markup.Bounds);
                Assert.NotEmpty(layer.Drawing.Children);
                Assert.Same(layer.Drawing, surface.Markup);
                Assert.Same(markup, layer.HitTest(new Point(90, 110)));
                Assert.Null(layer.HitTest(new Point(10, 10)));
                Assert.Empty(surface.Overlay.Children);
                Assert.Same(content, surface.Content);
                Assert.NotEmpty(surface.Content.Children);
                Assert.Equal(Transform.Identity, surface.Transform);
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
    public void Selected_rectangle_translates_on_drag_and_clears_on_empty_space()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                session.Load(path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                surface.Attach(new RectangleTool(layer, surface.Overlay));

                var firstStart = new Point(40, 50);
                var firstEnd = new Point(140, 180);
                surface.PointerDown(firstStart);
                surface.PointerMove(new Point(90, 100));
                surface.PointerUp(firstEnd);

                var secondStart = new Point(220, 60);
                var secondEnd = new Point(320, 160);
                surface.PointerDown(secondStart);
                surface.PointerMove(new Point(260, 100));
                surface.PointerUp(secondEnd);

                var first = Assert.IsType<RectangleMarkup>(layer.Items[0]);
                var second = Assert.IsType<RectangleMarkup>(layer.Items[1]);
                Assert.Equal(new Rect(firstStart, firstEnd), first.Bounds);
                Assert.Equal(new Rect(secondStart, secondEnd), second.Bounds);

                var onFirst = new Point(90, 110);
                Assert.Same(first, layer.HitTest(onFirst));
                surface.PointerDown(onFirst);
                Assert.Same(first, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);

                var onSecond = new Point(270, 110);
                Assert.Same(second, layer.HitTest(onSecond));
                surface.PointerDown(onSecond);
                Assert.Same(second, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(surface.Adorners.Bounds.Contains(onSecond));
                Assert.False(surface.Adorners.Bounds.Contains(onFirst));

                var drawn = DrawnRect(layer, 1);
                var target = new Point(300, 140);
                surface.PointerMove(target);
                var expected = new Rect(new Point(250, 90), new Point(350, 190));
                Assert.Equal(expected, second.Bounds);
                Assert.Equal(new Rect(firstStart, firstEnd), first.Bounds);
                Assert.Equal(drawn, DrawnRect(layer, 1));
                Assert.NotEmpty(surface.Overlay.Children);

                surface.PointerUp(target);
                Assert.Equal(expected, second.Bounds);
                Assert.Equal(expected, DrawnRect(layer, 1));
                Assert.Equal(new Rect(firstStart, firstEnd), DrawnRect(layer, 0));
                Assert.Empty(surface.Overlay.Children);
                Assert.Same(second, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(surface.Adorners.Bounds.Contains(new Point(300, 140)));

                var handle = new Point(expected.Left + 2, expected.Top + 2);
                Assert.True(second.HitsHandle(handle));
                surface.PointerDown(handle);
                surface.PointerMove(new Point(handle.X + 40, handle.Y));
                surface.PointerUp(new Point(handle.X + 40, handle.Y));
                Assert.Equal(expected, second.Bounds);
                Assert.Equal(expected, DrawnRect(layer, 1));
                Assert.Same(second, surface.Selected);

                surface.PointerDown(new Point(8, 8));
                Assert.Null(surface.Selected);
                Assert.Empty(surface.Adorners.Children);
                Assert.Equal(expected, second.Bounds);
                Assert.Equal(expected, DrawnRect(layer, 1));
                Assert.Same(content, surface.Content);
                Assert.NotEmpty(surface.Content.Children);
                Assert.Equal(Transform.Identity, surface.Transform);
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
    public void Line_tool_adds_a_segment_that_selects_translates_and_leaves_rectangles_working()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                session.Load(path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                var start = new Point(40, 40);
                var end = new Point(160, 140);
                surface.Attach(new LineTool(layer, surface.Overlay));
                surface.PointerDown(start);
                surface.PointerMove(new Point(90, 80));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(end);

                var line = Assert.IsType<LineMarkup>(Assert.Single(layer.Items));
                Assert.Equal(start, line.Start);
                Assert.Equal(end, line.End);
                Assert.Equal(1, line.Thickness);
                Assert.Equal(Colors.Black, line.Color);
                var onSegment = new Point(100, 90);
                var offSegment = new Point(40, 140);
                Assert.True(line.Bounds.Contains(offSegment));
                Assert.False(line.HitTest(offSegment));
                Assert.True(line.HitTest(onSegment));
                Assert.Same(line, layer.HitTest(onSegment));
                Assert.Null(layer.HitTest(new Point(8, 8)));
                Assert.Empty(surface.Overlay.Children);
                var drawn = DrawnLine(layer, 0);
                Assert.Equal(start, drawn.StartPoint);
                Assert.Equal(end, drawn.EndPoint);

                surface.PointerDown(onSegment);
                Assert.Same(line, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(line.HitsHandle(start));
                var delta = new Vector(30, -10);
                var target = onSegment + delta;
                surface.PointerMove(target);
                Assert.Equal(start + delta, line.Start);
                Assert.Equal(end + delta, line.End);
                Assert.Equal(start, DrawnLine(layer, 0).StartPoint);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(target);
                Assert.Equal(start + delta, line.Start);
                Assert.Equal(end + delta, line.End);
                Assert.Equal(start + delta, DrawnLine(layer, 0).StartPoint);
                Assert.Equal(end + delta, DrawnLine(layer, 0).EndPoint);
                Assert.Empty(surface.Overlay.Children);
                Assert.Same(line, surface.Selected);

                var handle = line.Start;
                Assert.True(line.HitsHandle(handle));
                surface.PointerDown(handle);
                surface.PointerMove(handle + new Vector(24, 16));
                surface.PointerUp(handle + new Vector(24, 16));
                Assert.Equal(start + delta, line.Start);
                Assert.Equal(end + delta, line.End);

                surface.Attach(new RectangleTool(layer, surface.Overlay));
                var rectStart = new Point(220, 40);
                var rectEnd = new Point(340, 160);
                surface.PointerDown(rectStart);
                surface.PointerMove(new Point(280, 100));
                surface.PointerUp(rectEnd);
                var rectangle = Assert.IsType<RectangleMarkup>(layer.Items[1]);
                Assert.Equal(new Rect(rectStart, rectEnd), rectangle.Bounds);
                Assert.Same(line, layer.Items[0]);
                var onRectangle = new Point(280, 100);
                surface.PointerDown(onRectangle);
                Assert.Same(rectangle, surface.Selected);
                var moved = new Point(310, 130);
                surface.PointerMove(moved);
                surface.PointerUp(moved);
                var rectDelta = moved - onRectangle;
                Assert.Equal(Rect.Offset(new Rect(rectStart, rectEnd), rectDelta), rectangle.Bounds);
                Assert.Equal(start + delta, line.Start);
                Assert.Equal(end + delta, line.End);
                Assert.Same(content, surface.Content);
                Assert.NotEmpty(surface.Content.Children);
                Assert.Equal(Transform.Identity, surface.Transform);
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
            Assert.Same(session.Markup.Drawing, surface.Markup);
            Assert.Empty(surface.Markup.Children);
            Assert.Empty(surface.Overlay.Children);
            Assert.Empty(surface.Adorners.Children);
            Assert.Null(surface.Selected);
            Assert.Equal(Transform.Identity, surface.Transform);
        }

        Assert.Empty(session.Markup.Items);
    }

    private static LineGeometry DrawnLine(MarkupLayer layer, int index)
    {
        var drawing = Assert.IsType<GeometryDrawing>(layer.Drawing.Children[index]);
        return Assert.IsType<LineGeometry>(drawing.Geometry);
    }

    private static Rect DrawnRect(MarkupLayer layer, int index)
    {
        var drawing = Assert.IsType<GeometryDrawing>(layer.Drawing.Children[index]);
        var geometry = Assert.IsType<RectangleGeometry>(drawing.Geometry);
        return geometry.Rect;
    }
}
