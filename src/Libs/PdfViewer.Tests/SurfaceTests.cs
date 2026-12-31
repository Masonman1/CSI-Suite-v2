using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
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
            Assert.Same(layer.Highlights, page.Highlights);
            Assert.Same(layer.Marks, page.Marks);
            Assert.Empty(page.Highlights.Children);
            Assert.Empty(page.Marks.Children);
            Assert.NotNull(page.Overlay);
            Assert.Empty(page.Overlay.Children);
            Assert.NotNull(page.BandPreview);
            Assert.Empty(page.BandPreview.Children);
            Assert.NotNull(page.Adorners);
            Assert.Empty(page.Adorners.Children);
            Assert.Null(page.Selected);
            Assert.Equal(Transform.Identity, page.Transform);
            Assert.Null(layer.HitTest(new Point(0, 0)));
            ViewerTestHost.Await(session.SaveAsync());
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
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                Assert.NotEmpty(surface.Content.Children);
                Assert.Same(session.Markup.Highlights, surface.Highlights);
                Assert.Same(session.Markup.Marks, surface.Marks);
                var content = surface.Content;
                surface.SetZoom(2);
                surface.Pan(12, 24);
                var matrix = surface.Transform.Value;
                Assert.Equal(2, matrix.M11);
                Assert.Equal(2, matrix.M22);
                Assert.Equal(12, matrix.OffsetX);
                Assert.Equal(24, matrix.OffsetY);
                Assert.Same(content, surface.Content);
                Assert.Same(session.Markup.Highlights, surface.Highlights);
                Assert.Same(session.Markup.Marks, surface.Marks);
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
    public void Hand_drag_pans_the_transform_without_rebuilding_content()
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
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var drawing = surface.Content.Children[0];
                var count = surface.Content.Children.Count;
                var view = new SurfacePageView();
                view.SetHand(true);
                view.Show(surface);
                view.Press(new Point(10, 12), 1);
                view.Move(new Point(40, 57));
                view.Release(new Point(40, 57));
                var matrix = surface.Transform.Value;
                Assert.Equal(30, matrix.OffsetX);
                Assert.Equal(45, matrix.OffsetY);
                Assert.Equal(1, matrix.M11);
                Assert.Equal(count, surface.Content.Children.Count);
                Assert.Same(drawing, surface.Content.Children[0]);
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
    public void Text_drag_selects_fragments_and_zoom_drag_fits_the_rect()
    {
        ViewerTestHost.RunSta(() =>
        {
            var fragments = new[]
            {
                new PageFragment("Hello", new Rect(10, 10, 40, 12), new Rect(10, 10, 90, 12), "Helvetica", 12),
                new PageFragment("World", new Rect(60, 10, 40, 12), new Rect(10, 10, 90, 12), "Helvetica", 12)
            };
            var selected = TextSelection.Hit(fragments, new Point(0, 0), new Point(55, 30));
            Assert.Equal("Hello", selected.Text);
            Assert.Equal(fragments[0].Bounds, Assert.Single(selected.Bands));

            var surface = new PageSurface();
            var view = new SurfacePageView();
            view.SetFragments(fragments);
            view.SetTextSelect(true);
            view.Show(surface);
            view.Press(new Point(0, 0), 1);
            view.Move(new Point(100, 30));
            view.Release(new Point(100, 30));
            Assert.Equal("Hello World", view.SelectedText);

            view.SetTextSelect(false);
            view.SetZoomTool(true);
            view.Measure(new Size(200, 100));
            view.Arrange(new Rect(0, 0, 200, 100));
            view.Press(new Point(20, 10), 1);
            view.Move(new Point(120, 60));
            view.Release(new Point(120, 60));
            var camera = view.Camera();
            Assert.Equal(2, camera.Zoom);
            Assert.Equal(-40, camera.PanX);
            Assert.Equal(-20, camera.PanY);
            Assert.Empty(surface.Content.Children);
        });
    }

    [Fact]
    public void Text_drag_covers_only_the_words_in_the_drag_range()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Alpha", 72, 520, "Helvetica", 12);
                    page.AddText("Bravo", 160, 520, "Helvetica", 12);
                    page.AddText("Charlie", 250, 520, "Helvetica", 12);
                    page.AddText("Delta", 72, 400, "Helvetica", 12);
                    page.AddText("Echo", 160, 400, "Helvetica", 12);
                    page.AddText("Foxtrot", 250, 400, "Helvetica", 12);
                })
                .Save(path);
            var highlightDefaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            var strikeDefaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(6, fragments.Count);
                var alpha = fragments[0];
                var bravo = fragments[1];
                var charlie = fragments[2];
                var delta = fragments[3];
                var echo = fragments[4];
                var foxtrot = fragments[5];
                Assert.Equal("Alpha", alpha.Text);
                Assert.Equal("Bravo", bravo.Text);
                Assert.Equal("Charlie", charlie.Text);
                Assert.Equal("Delta", delta.Text);
                Assert.Equal("Echo", echo.Text);
                Assert.Equal("Foxtrot", foxtrot.Text);
                Assert.Equal(alpha.LineBox, bravo.LineBox);
                Assert.Equal(bravo.LineBox, charlie.LineBox);
                Assert.Equal(delta.LineBox, echo.LineBox);
                Assert.Equal(echo.LineBox, foxtrot.LineBox);
                Assert.NotEqual(alpha.LineBox, delta.LineBox);

                var oneWord = TextSelection.Hit(fragments, Center(alpha.Bounds), new Point(alpha.Bounds.Right, Center(alpha.Bounds).Y));
                Assert.Equal("Alpha", oneWord.Text);
                Assert.Equal(alpha.Bounds, Assert.Single(oneWord.Bands));

                var reverse = TextSelection.Hit(fragments, new Point(bravo.Bounds.Right, Center(bravo.Bounds).Y), Center(alpha.Bounds));
                Assert.Equal("Alpha Bravo", reverse.Text);
                Assert.Equal(2, reverse.Bands.Count);
                Assert.Equal(alpha.Bounds, reverse.Bands[0]);
                Assert.Equal(bravo.Bounds, reverse.Bands[1]);

                var across = TextSelection.Hit(fragments, Center(bravo.Bounds), Center(echo.Bounds));
                Assert.Equal("Bravo Charlie\nDelta Echo", across.Text);
                Assert.Equal(4, across.Bands.Count);
                Assert.Equal(bravo.Bounds, across.Bands[0]);
                Assert.Equal(charlie.Bounds, across.Bands[1]);
                Assert.Equal(delta.Bounds, across.Bands[2]);
                Assert.Equal(echo.Bounds, across.Bands[3]);

                var view = new SurfacePageView();
                var surface = session.Page(1);
                view.SetFragments(fragments);
                view.SetTextSelect(true);
                view.Show(surface);
                view.Press(Center(bravo.Bounds), 1);
                view.Move(Center(echo.Bounds));
                view.Release(Center(echo.Bounds));
                Assert.Equal("Bravo Charlie\nDelta Echo", view.SelectedText);

                var highlightBands = HighlightBand.Lines(fragments, Center(bravo.Bounds), Center(echo.Bounds));
                Assert.Equal(2, highlightBands.Count);
                AssertLineBand(highlightBands[0], bravo, charlie);
                AssertLineBand(highlightBands[1], delta, echo);
                Assert.False(highlightBands[0].IntersectsWith(alpha.Bounds));
                Assert.False(highlightBands[1].IntersectsWith(foxtrot.Bounds));

                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, highlightDefaults, fragments));
                Draw(surface, Center(alpha.Bounds), new Point(alpha.Bounds.Right, Center(alpha.Bounds).Y));
                var oneHighlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                AssertGlyphBand(alpha, Assert.Single(oneHighlight.Bands));
                Assert.False(oneHighlight.HitTest(Center(bravo.Bounds)));
                Assert.False(oneHighlight.HitTest(Center(charlie.Bounds)));

                surface.Layer.Clear();
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, highlightDefaults, fragments));
                Draw(surface, Center(bravo.Bounds), Center(echo.Bounds));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal<Rect>(highlightBands, highlight.Bands);
                Assert.False(highlight.HitTest(Center(alpha.Bounds)));
                Assert.False(highlight.HitTest(Center(foxtrot.Bounds)));
                Assert.True(highlight.HitTest(Center(bravo.Bounds)));
                Assert.True(highlight.HitTest(Center(charlie.Bounds)));
                Assert.True(highlight.HitTest(Center(delta.Bounds)));
                Assert.True(highlight.HitTest(Center(echo.Bounds)));

                surface.Layer.Clear();
                surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, strikeDefaults, fragments));
                Draw(surface, Center(bravo.Bounds), Center(echo.Bounds));
                var strike = Assert.IsType<StrikeThroughMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal<Rect>(highlightBands, strike.Bands);
                Assert.False(strike.HitTest(Center(alpha.Bounds)));
                Assert.False(strike.HitTest(Center(foxtrot.Bounds)));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Rectangle_tool_adds_one_markup_and_hit_tests_inside_its_bounds()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                var start = new Point(40, 50);
                var end = new Point(140, 180);
                var defaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
                surface.Attach(new RectangleTool(layer, surface.Overlay, defaults));
                surface.PointerDown(start);
                surface.PointerMove(new Point(90, 100));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(end);

                var markup = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                Assert.Equal(new Rect(start, end), markup.Bounds);
                Assert.NotEmpty(layer.Marks.Children);
                Assert.Same(layer.Marks, surface.Marks);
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

            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Selected_rectangle_translates_on_drag_and_clears_on_empty_space()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                surface.Attach(new RectangleTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));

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
                surface.Stop();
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

                var outer = new Point(expected.Left - 2, expected.Top - 2);
                Assert.True(second.HitsHandle(outer));
                Assert.True(second.HitTest(outer));
                Assert.Same(second, layer.HitTest(outer));
                surface.PointerDown(outer);
                Assert.Same(second, surface.Selected);
                var outerTarget = outer + new Vector(-12, -8);
                surface.PointerMove(outerTarget);
                Assert.Equal(outerTarget, second.Bounds.TopLeft);
                Assert.Equal(expected.BottomRight, second.Bounds.BottomRight);
                Assert.Equal(new Rect(outerTarget, expected.BottomRight), DrawnRect(layer, 1));
                surface.PointerUp(outerTarget);
                expected = second.Bounds;
                Assert.Same(second, surface.Selected);

                var handle = new Point(expected.Left + 2, expected.Top + 2);
                Assert.True(second.HitsHandle(handle));
                var opposite = expected.BottomRight;
                var resizedHandle = new Point(handle.X + 40, handle.Y);
                surface.PointerDown(handle);
                Assert.Same(second, surface.Selected);
                surface.PointerMove(resizedHandle);
                var resized = new Rect(resizedHandle, opposite);
                Assert.Equal(resized, second.Bounds);
                Assert.Equal(resized, DrawnRect(layer, 1));
                Assert.Equal(opposite, second.Bounds.BottomRight);
                surface.PointerUp(resizedHandle);
                Assert.Equal(resized, second.Bounds);
                Assert.Equal(resized, DrawnRect(layer, 1));
                Assert.Same(second, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);

                surface.PointerDown(new Point(8, 8));
                Assert.Null(surface.Selected);
                Assert.Empty(surface.Adorners.Children);
                Assert.Equal(resized, second.Bounds);
                Assert.Equal(resized, DrawnRect(layer, 1));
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

            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Line_tool_adds_a_segment_that_selects_translates_and_leaves_rectangles_working()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                var start = new Point(40, 40);
                var end = new Point(160, 140);
                var lineDefaults = LoadDefaults(storePath, SurfaceToolKind.Line);
                surface.Attach(new LineTool(layer, surface.Overlay, lineDefaults));
                surface.PointerDown(start);
                surface.PointerMove(new Point(90, 80));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(end);

                var line = Assert.IsType<LineMarkup>(Assert.Single(layer.Items));
                Assert.Equal(start, line.Start);
                Assert.Equal(end, line.End);
                Assert.Equal(SurfaceStroke.FallbackThickness, line.Thickness);
                Assert.Equal(SurfaceStroke.FallbackColor, line.Color);
                var onSegment = new Point(100, 90);
                var offSegment = new Point(40, 140);
                Assert.True(line.Bounds.Contains(offSegment));
                Assert.False(line.HitTest(offSegment));
                Assert.True(line.HitTest(onSegment));
                Assert.True(line.HitTest(start));
                Assert.True(line.HitsHandle(start));
                Assert.Same(line, layer.HitTest(onSegment));
                Assert.Same(line, layer.HitTest(start));
                Assert.Null(layer.HitTest(new Point(8, 8)));
                Assert.Empty(surface.Overlay.Children);
                var drawn = DrawnLine(layer, 0);
                Assert.Equal(start, drawn.StartPoint);
                Assert.Equal(end, drawn.EndPoint);

                surface.Stop();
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
                var movedStart = handle + new Vector(24, 16);
                var fixedEnd = line.End;
                surface.PointerDown(handle);
                Assert.Same(line, surface.Selected);
                surface.PointerMove(movedStart);
                Assert.Equal(movedStart, line.Start);
                Assert.Equal(fixedEnd, line.End);
                Assert.Equal(movedStart, DrawnLine(layer, 0).StartPoint);
                Assert.Equal(fixedEnd, DrawnLine(layer, 0).EndPoint);
                surface.PointerUp(movedStart);
                Assert.Equal(movedStart, line.Start);
                Assert.Equal(fixedEnd, line.End);
                Assert.Same(line, surface.Selected);

                surface.Attach(new RectangleTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));
                var rectStart = new Point(220, 40);
                var rectEnd = new Point(340, 160);
                surface.PointerDown(rectStart);
                surface.PointerMove(new Point(280, 100));
                surface.PointerUp(rectEnd);
                var rectangle = Assert.IsType<RectangleMarkup>(layer.Items[1]);
                Assert.Equal(new Rect(rectStart, rectEnd), rectangle.Bounds);
                Assert.Same(line, layer.Items[0]);
                var onRectangle = new Point(280, 100);
                surface.Stop();
                surface.PointerDown(onRectangle);
                Assert.Same(rectangle, surface.Selected);
                var moved = new Point(310, 130);
                surface.PointerMove(moved);
                surface.PointerUp(moved);
                var rectDelta = moved - onRectangle;
                Assert.Equal(Rect.Offset(new Rect(rectStart, rectEnd), rectDelta), rectangle.Bounds);
                Assert.Equal(movedStart, line.Start);
                Assert.Equal(fixedEnd, line.End);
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

            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Arrow_tool_adds_a_segment_that_selects_translates_and_leaves_lines_working()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var content = surface.Content;
                var layer = session.Markup;
                var start = new Point(40, 40);
                var end = new Point(160, 140);
                var arrowDefaults = LoadDefaults(storePath, SurfaceToolKind.Arrow);
                Assert.Equal(SurfaceStroke.FallbackColor, arrowDefaults.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, arrowDefaults.Thickness);
                surface.Attach(new ArrowTool(layer, surface.Overlay, arrowDefaults));
                surface.PointerDown(start);
                surface.PointerMove(new Point(90, 80));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(end);

                var arrow = Assert.IsType<ArrowMarkup>(Assert.Single(layer.Items));
                Assert.Equal(start, arrow.Start);
                Assert.Equal(end, arrow.End);
                Assert.Equal(SurfaceStroke.FallbackThickness, arrow.Thickness);
                Assert.Equal(SurfaceStroke.FallbackColor, arrow.Color);
                var onSegment = new Point(100, 90);
                var offSegment = new Point(40, 140);
                Assert.True(arrow.Bounds.Contains(offSegment));
                Assert.False(arrow.HitTest(offSegment));
                Assert.True(arrow.HitTest(onSegment));
                Assert.True(arrow.HitTest(start));
                Assert.True(arrow.HitsHandle(start));
                Assert.Same(arrow, layer.HitTest(onSegment));
                Assert.Same(arrow, layer.HitTest(start));
                Assert.Null(layer.HitTest(new Point(8, 8)));
                Assert.Empty(surface.Overlay.Children);
                Assert.NotEmpty(layer.Marks.Children);
                AssertStroke(layer, 0, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);

                surface.Stop();
                surface.PointerDown(onSegment);
                Assert.Same(arrow, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(arrow.HitsHandle(start));
                var delta = new Vector(30, -10);
                var target = onSegment + delta;
                surface.PointerMove(target);
                Assert.Equal(start + delta, arrow.Start);
                Assert.Equal(end + delta, arrow.End);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(target);
                Assert.Equal(start + delta, arrow.Start);
                Assert.Equal(end + delta, arrow.End);
                Assert.Empty(surface.Overlay.Children);
                Assert.Same(arrow, surface.Selected);

                var handle = arrow.Start;
                Assert.True(arrow.HitsHandle(handle));
                var movedStart = handle + new Vector(24, 16);
                var fixedEnd = arrow.End;
                surface.PointerDown(handle);
                Assert.Same(arrow, surface.Selected);
                surface.PointerMove(movedStart);
                Assert.Equal(movedStart, arrow.Start);
                Assert.Equal(fixedEnd, arrow.End);
                surface.PointerUp(movedStart);
                Assert.Equal(movedStart, arrow.Start);
                Assert.Equal(fixedEnd, arrow.End);
                Assert.Same(arrow, surface.Selected);

                surface.Attach(new LineTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Line)));
                var lineStart = new Point(220, 40);
                var lineEnd = new Point(340, 160);
                surface.PointerDown(lineStart);
                surface.PointerMove(new Point(280, 100));
                surface.PointerUp(lineEnd);
                var line = Assert.IsType<LineMarkup>(layer.Items[1]);
                Assert.Equal(lineStart, line.Start);
                Assert.Equal(lineEnd, line.End);
                Assert.Same(arrow, layer.Items[0]);
                var onLine = new Point(280, 100);
                surface.Stop();
                surface.PointerDown(onLine);
                Assert.Same(line, surface.Selected);
                var moved = new Point(310, 130);
                surface.PointerMove(moved);
                surface.PointerUp(moved);
                var lineDelta = moved - onLine;
                Assert.Equal(lineStart + lineDelta, line.Start);
                Assert.Equal(lineEnd + lineDelta, line.End);
                Assert.Equal(movedStart, arrow.Start);
                Assert.Equal(fixedEnd, arrow.End);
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

            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Cloud_scallops_start_outside_the_shape()
    {
        ViewerTestHost.RunSta(() =>
        {
            var vertex = new Rect(new Point(20, 20), new Point(120, 120));
            var plain = CloudGeometry(invert: false);
            var inverted = CloudGeometry(invert: true);
            Assert.True(plain.Bounds.Left < vertex.Left - 1);
            Assert.True(plain.Bounds.Top < vertex.Top - 1);
            Assert.True(plain.Bounds.Right > vertex.Right + 1);
            Assert.True(plain.Bounds.Bottom > vertex.Bottom + 1);
            Assert.True(inverted.Bounds.Left >= vertex.Left - 0.5);
            Assert.True(inverted.Bounds.Top >= vertex.Top - 0.5);
            Assert.True(inverted.Bounds.Right <= vertex.Right + 0.5);
            Assert.True(inverted.Bounds.Bottom <= vertex.Bottom + 0.5);
        });
    }

    [Fact]
    public void Cloud_tool_builds_a_polygon_that_selects_translates_and_discards_short_or_flat_results()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var store = new UIPersistence(storePath);
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Cloud)));
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Cloud);
            Assert.Equal(SurfaceStroke.FallbackColor, defaults.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, defaults.Thickness);
            Assert.Equal(SurfaceStroke.FallbackColor.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Cloud)));
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new CloudTool(layer, surface.Overlay, defaults));

                var first = new Point(40, 40);
                var second = new Point(160, 40);
                var third = new Point(100, 140);
                surface.PointerDown(first);
                surface.PointerUp(first);
                Assert.True(surface.Pending);
                surface.PointerMove(new Point(90, 50));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerDown(second);
                surface.PointerUp(second);
                surface.PointerDown(third);
                surface.PointerUp(third);
                Assert.True(surface.Pending);
                surface.PointerMove(new Point(70, 80));
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerDown(first);
                surface.PointerUp(first);

                var cloud = Assert.IsType<CloudMarkup>(Assert.Single(layer.Items));
                Assert.Equal(3, cloud.Vertices.Count);
                Assert.Equal(first, cloud.Vertices[0]);
                Assert.Equal(second, cloud.Vertices[1]);
                Assert.Equal(third, cloud.Vertices[2]);
                Assert.Equal(SurfaceStroke.FallbackColor, cloud.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, cloud.Thickness);
                Assert.Same(cloud, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);
                Assert.True(cloud.HitTest(new Point(100, 70)));
                Assert.True(cloud.HitsHandle(first));
                Assert.Same(cloud, layer.HitTest(new Point(100, 70)));
                Assert.Null(layer.HitTest(new Point(8, 8)));

                surface.Stop();
                var delta = new Vector(12, 8);
                var onCloud = new Point(100, 70);
                surface.PointerDown(onCloud);
                surface.PointerMove(onCloud + delta);
                surface.PointerUp(onCloud + delta);
                Assert.Equal(first + delta, cloud.Vertices[0]);
                Assert.Equal(second + delta, cloud.Vertices[1]);
                Assert.Equal(third + delta, cloud.Vertices[2]);
                Assert.Same(cloud, surface.Selected);

                var vertex = cloud.Vertices[1];
                var movedVertex = vertex + new Vector(-8, 16);
                var fixedFirst = cloud.Vertices[0];
                var fixedThird = cloud.Vertices[2];
                surface.PointerDown(vertex);
                Assert.Same(cloud, surface.Selected);
                surface.PointerMove(movedVertex);
                Assert.Equal(fixedFirst, cloud.Vertices[0]);
                Assert.Equal(movedVertex, cloud.Vertices[1]);
                Assert.Equal(fixedThird, cloud.Vertices[2]);
                surface.PointerUp(movedVertex);
                Assert.Equal(fixedFirst, cloud.Vertices[0]);
                Assert.Equal(movedVertex, cloud.Vertices[1]);
                Assert.Equal(fixedThird, cloud.Vertices[2]);
                Assert.Same(cloud, surface.Selected);

                surface.PointerDown(new Point(8, 8));
                Assert.Null(surface.Selected);
                Assert.Empty(surface.Adorners.Children);

                surface.Attach(new CloudTool(layer, surface.Overlay, defaults));
                surface.PointerDown(new Point(200, 40));
                surface.PointerUp(new Point(200, 40));
                surface.PointerDown(new Point(260, 40));
                surface.PointerUp(new Point(260, 40));
                Assert.True(surface.Finish());
                Assert.Single(layer.Items);
                Assert.True(surface.Pending);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.True(surface.DoubleClick(new Point(260, 80)));
                Assert.Single(layer.Items);
                Assert.True(surface.Pending);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerDown(new Point(230, 120));
                surface.PointerUp(new Point(230, 120));
                Assert.True(surface.Finish());
                var continued = Assert.IsType<CloudMarkup>(layer.Items[1]);
                Assert.Equal(new Point(200, 40), continued.Vertices[0]);
                Assert.Equal(new Point(260, 40), continued.Vertices[1]);
                Assert.Equal(new Point(230, 120), continued.Vertices[2]);
                Assert.Same(continued, surface.Selected);
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);

                surface.PointerDown(new Point(200, 180));
                surface.PointerUp(new Point(200, 180));
                surface.PointerDown(new Point(200.2, 180.2));
                surface.PointerUp(new Point(200.2, 180.2));
                surface.PointerDown(new Point(200.4, 180.1));
                surface.PointerUp(new Point(200.4, 180.1));
                Assert.True(surface.DoubleClick(new Point(210, 190)));
                Assert.Equal(2, layer.Items.Count);
                Assert.False(surface.Pending);

                surface.PointerDown(new Point(40, 200));
                surface.PointerUp(new Point(40, 200));
                surface.PointerDown(new Point(120, 200));
                surface.PointerUp(new Point(120, 200));
                surface.PointerDown(new Point(80, 260));
                surface.PointerUp(new Point(80, 260));
                Assert.True(surface.Finish());
                var entered = Assert.IsType<CloudMarkup>(layer.Items[2]);
                Assert.Equal(new Point(40, 200), entered.Vertices[0]);
                Assert.Same(entered, surface.Selected);

                surface.Attach(new CloudTool(layer, surface.Overlay, defaults));
                surface.PointerDown(new Point(220, 220));
                surface.PointerUp(new Point(220, 220));
                Assert.True(surface.Cancel());
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);
                Assert.Equal(3, layer.Items.Count);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Cloud_close_on_selected_text_commits_without_starting_edit()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new TextBoxTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.TextBox)));
                Draw(surface, new Point(40, 50), new Point(180, 140));
                var text = Assert.IsType<TextBoxMarkup>(Assert.Single(layer.Items));
                surface.CommitEdit("Note");
                Assert.Same(text, surface.Selected);

                var defaults = LoadDefaults(storePath, SurfaceToolKind.Cloud);
                surface.Attach(new CloudTool(layer, surface.Overlay, defaults));
                var view = new SurfacePageView();
                view.Measure(new Size(400, 500));
                view.Arrange(new Rect(0, 0, 400, 500));
                view.Show(surface);

                var first = new Point(40, 200);
                var second = new Point(160, 200);
                var third = new Point(100, 280);
                surface.PointerDown(first);
                surface.PointerUp(first);
                surface.PointerDown(second);
                surface.PointerUp(second);
                Assert.True(surface.Pending);
                Assert.True(surface.TryPrepareTextBoxMenu(new Point(80, 90)));
                Assert.Same(text, surface.Selected);
                Assert.False(surface.TryBeginEdit(new Point(80, 90)));
                Assert.False(surface.IsEditing);
                view.Press(new Point(80, 90), 2);
                Assert.True(surface.Pending);
                Assert.False(surface.IsEditing);
                Assert.Single(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.Same(text, surface.Selected);

                surface.PointerDown(third);
                surface.PointerUp(third);
                Assert.True(surface.TryPrepareTextBoxMenu(new Point(80, 90)));
                Assert.Same(text, surface.Selected);
                view.Press(new Point(80, 90), 2);
                var cloud = Assert.IsType<CloudMarkup>(layer.Items[1]);
                Assert.Equal(3, cloud.Vertices.Count);
                Assert.Equal(first, cloud.Vertices[0]);
                Assert.Equal(second, cloud.Vertices[1]);
                Assert.Equal(third, cloud.Vertices[2]);
                Assert.Same(cloud, surface.Selected);
                Assert.False(surface.Pending);
                Assert.False(surface.IsEditing);
                Assert.False(view.IsEditing);
                Assert.Empty(surface.Overlay.Children);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Stroke_lifecycle_keeps_drag_create_and_owns_click_escape_and_selection()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                var drag = Math.Max(
                    SystemParameters.MinimumHorizontalDragDistance,
                    SystemParameters.MinimumVerticalDragDistance);
                surface.Attach(new LineTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Line)));

                var dragStart = new Point(40, 40);
                var dragEnd = new Point(160, 140);
                surface.PointerDown(dragStart);
                surface.PointerMove(new Point(90, 80));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(dragEnd);
                var dragged = Assert.IsType<LineMarkup>(Assert.Single(layer.Items));
                Assert.Equal(dragStart, dragged.Start);
                Assert.Equal(dragEnd, dragged.End);
                Assert.Same(dragged, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.Empty(surface.Overlay.Children);

                var clickStart = new Point(200, 40);
                var clickEnd = new Point(280, 120);
                surface.PointerDown(clickStart);
                surface.PointerUp(clickStart);
                Assert.Single(layer.Items);
                Assert.True(surface.Pending);
                surface.PointerMove(new Point(240, 80));
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerDown(clickEnd);
                surface.PointerUp(clickEnd);
                Assert.Equal(2, layer.Items.Count);
                var clicked = Assert.IsType<LineMarkup>(layer.Items[1]);
                Assert.Equal(clickStart, clicked.Start);
                Assert.Equal(clickEnd, clicked.End);
                Assert.Same(clicked, surface.Selected);
                Assert.False(surface.Pending);

                var tap = new Point(40, 200);
                surface.PointerDown(tap);
                surface.PointerMove(new Point(tap.X + (drag / 2), tap.Y));
                surface.PointerUp(new Point(tap.X + (drag / 2), tap.Y));
                Assert.Equal(2, layer.Items.Count);
                Assert.True(surface.Pending);
                Assert.True(surface.Cancel());
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);
                Assert.Equal(2, layer.Items.Count);

                surface.PointerDown(new Point(40, 240));
                surface.PointerUp(new Point(40, 240));
                surface.PointerDown(new Point(40, 240));
                surface.PointerUp(new Point(40, 240));
                Assert.Equal(2, layer.Items.Count);
                Assert.False(surface.Pending);

                surface.Attach(new RectangleTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));
                var rectStart = new Point(220, 180);
                var rectEnd = new Point(320, 260);
                Draw(surface, rectStart, rectEnd);
                var rectangle = Assert.IsType<RectangleMarkup>(layer.Items[2]);
                Assert.Equal(new Rect(rectStart, rectEnd), rectangle.Bounds);
                Assert.Same(rectangle, surface.Selected);

                surface.PointerDown(new Point(40, 300));
                surface.PointerUp(new Point(40, 300));
                Assert.True(surface.Pending);
                surface.PointerDown(new Point(120, 380));
                surface.PointerUp(new Point(120, 380));
                var clickedRect = Assert.IsType<RectangleMarkup>(layer.Items[3]);
                Assert.Equal(new Rect(new Point(40, 300), new Point(120, 380)), clickedRect.Bounds);
                Assert.Same(clickedRect, surface.Selected);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Text_tools_use_drag_only_lifecycle_and_cancel_without_commit()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new TextBoxTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.TextBox)));

                var boxStart = new Point(40, 50);
                var boxEnd = new Point(180, 140);
                surface.PointerDown(boxStart);
                surface.PointerMove(new Point(90, 90));
                Assert.Empty(layer.Items);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.True(surface.Cancel());
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(layer.Items);

                surface.PointerDown(boxStart);
                surface.PointerUp(boxStart);
                Assert.Empty(layer.Items);
                Assert.False(surface.Pending);
                Assert.False(surface.IsEditing);
                surface.PointerDown(boxStart);
                surface.PointerMove(new Point(90, 90));
                Assert.NotEmpty(surface.Overlay.Children);
                surface.PointerUp(boxEnd);
                var draggedBox = Assert.IsType<TextBoxMarkup>(Assert.Single(layer.Items));
                Assert.True(surface.IsEditing);
                surface.CommitEdit("Box");
                Assert.Equal("Box", draggedBox.Text);
                Assert.Same(draggedBox, surface.Selected);

                surface.Attach(new TypewriterTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Typewriter)));
                var insertion = new Point(90, 140);
                surface.PointerDown(insertion);
                Assert.Single(layer.Items);
                Assert.True(surface.IsEditing);
                Assert.True(surface.Pending);
                surface.PointerMove(new Point(130, 180));
                Assert.True(surface.Cancel());
                Assert.False(surface.Pending);
                Assert.False(surface.IsEditing);
                Assert.Single(layer.Items);

                surface.PointerDown(insertion);
                Assert.True(surface.IsEditing);
                Assert.Single(layer.Items);
                surface.CommitEdit("Typed");
                var typed = Assert.IsType<TypewriterMarkup>(layer.Items[1]);
                Assert.Equal(insertion, typed.Insertion);
                Assert.Equal("Typed", typed.Text);
                Assert.False(surface.IsEditing);
                Assert.Same(typed, surface.Selected);

                surface.PointerDown(new Point(200, 80));
                Assert.True(surface.IsEditing);
                surface.CommitEdit("Next");
                var next = Assert.IsType<TypewriterMarkup>(layer.Items[2]);
                Assert.Equal(new Point(200, 80), next.Insertion);
                Assert.Equal("Next", next.Text);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Load_creates_only_the_first_page_surface()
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
                ViewerTestHost.Open(session, path);
                AssertLoaded(session, path);
                ViewerTestHost.Await(session.SaveAsync());

                ViewerTestHost.Open(session, ViewerTestHost.SamplePath);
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

    [Fact]
    public void Zoom_updates_the_page_transform_and_keeps_the_rendered_drawing()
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
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var drawing = surface.Content.Children[0];
                var view = new SurfacePageView();
                view.Measure(new Size(400, 500));
                view.Arrange(new Rect(0, 0, 400, 500));
                view.Show(surface);
                Assert.Null(view.ContentCache());
                Assert.Equal(1, view.Zoom());

                view.ZoomIn();
                Assert.Equal(SurfacePageView.WheelZoom(120), view.Zoom());
                Assert.Equal(view.Zoom(), surface.Transform.Value.M11);
                Assert.Equal(view.Zoom(), surface.Transform.Value.M22);
                Assert.Null(view.ContentCache());
                Assert.Same(drawing, surface.Content.Children[0]);
                Assert.True(surface.IsRendered);

                view.ZoomOut();
                Assert.Equal(1, view.Zoom());
                Assert.Equal(1, surface.Transform.Value.M11);
                Assert.Null(view.ContentCache());
                Assert.Same(drawing, surface.Content.Children[0]);

                var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, 120)
                {
                    RoutedEvent = UIElement.PreviewMouseWheelEvent
                };
                view.RaiseEvent(wheel);
                Assert.Equal(SurfacePageView.WheelZoom(120), view.Zoom());
                Assert.Equal(view.Zoom(), surface.Transform.Value.M11);
                Assert.Null(view.ContentCache());
                Assert.Same(drawing, surface.Content.Children[0]);
                Assert.Same(surface.Content, session.Page(1).Content);
                Assert.Single(session.Pages);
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
    public void Visiting_many_pages_does_not_keep_every_rendered_surface()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 12; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(CultureInfo.InvariantCulture), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var pane = Pane();
                for (var page = 1; page <= 12; page++)
                {
                    pane.Show(session, page, record: false);
                    ViewerTestHost.Await(pane.Ready);
                    Assert.True(session.Pages[page].IsRendered);
                }

                Assert.True(session.Pages.Count <= 8);
                Assert.True(session.Pages.ContainsKey(12));
                Assert.True(session.Pages[12].IsRendered);
                Assert.False(session.Pages.ContainsKey(1));
                var kept = session.Pages[12].Content.Children[0];
                pane.Show(session, 12, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Same(kept, session.Pages[12].Content.Children[0]);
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
    public void Load_of_a_large_document_creates_only_page_one()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 300; page++)
            {
                var label = page.ToString(CultureInfo.InvariantCulture);
                builder.AddPage(content => content.AddText(label, 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Await(session.LoadAsync(path));
                Assert.Equal(300, session.PageCount);
                Assert.Empty(session.Pages);
                Assert.True(session.PageSize(1).Width > 0);
                Assert.False(session.Pages.ContainsKey(1));
                Assert.False(session.Pages.ContainsKey(2));
                Assert.False(session.Pages.ContainsKey(300));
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
    public void Load_prepares_page_one_size_only()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Again", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Await(session.LoadAsync(path));
                var first = session.PageSize(1);
                Assert.True(first.Width > 0);
                Assert.True(first.Height > 0);
                Assert.Throws<ArgumentOutOfRangeException>(() => session.PageSize(2));
                Assert.Throws<ArgumentOutOfRangeException>(() => session.PageSize(3));
                Assert.Empty(session.Pages);
                Assert.False(session.Pages.ContainsKey(2));
                ViewerTestHost.Await(session.EnsureRenderedAsync(2));
                var second = session.PageSize(2);
                Assert.True(second.Width > 0);
                Assert.True(second.Height > 0);
                Assert.Throws<ArgumentOutOfRangeException>(() => session.PageSize(3));
                Assert.True(session.Pages.ContainsKey(2));
                Assert.False(session.Pages.ContainsKey(3));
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
    public void Requesting_page_two_creates_and_renders_only_that_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Again", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.Equal(3, session.PageCount);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.False(session.Pages.ContainsKey(2));
                Assert.False(session.Pages.ContainsKey(3));
                var first = session.Page(1);
                Assert.NotEmpty(first.Content.Children);
                Assert.True(first.IsRendered);

                var firstDrawing = first.Content.Children[0];
                ViewerTestHost.Await(session.EnsureRenderedAsync(1));
                Assert.Same(firstDrawing, first.Content.Children[0]);
                Assert.False(session.Pages.ContainsKey(2));
                Assert.False(session.Pages.ContainsKey(3));

                var second = session.Page(2);
                ViewerTestHost.Await(session.EnsureRenderedAsync(2));
                Assert.True(session.Pages.ContainsKey(2));
                Assert.True(second.IsRendered);
                Assert.NotEmpty(second.Content.Children);
                Assert.False(second.Content.Bounds.IsEmpty);
                Assert.Same(firstDrawing, first.Content.Children[0]);
                Assert.False(session.Pages.ContainsKey(3));

                var secondDrawing = second.Content.Children[0];
                ViewerTestHost.Await(session.EnsureRenderedAsync(2));
                Assert.Same(secondDrawing, second.Content.Children[0]);
                Assert.Same(firstDrawing, first.Content.Children[0]);
                Assert.False(session.Pages.ContainsKey(3));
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
    public void Second_show_of_the_held_page_does_not_render_again()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.Single(session.Pages);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.False(session.Pages.ContainsKey(2));
                var first = session.Page(1);
                var drawing = first.Content.Children[0];
                Assert.Same(first, session.Page(1));
                Assert.Same(drawing, session.Pages[1].Content.Children[0]);
                Assert.Single(session.Pages);
                var renders = 0;
                first.Rendered += (_, _) => renders++;

                var pane = Pane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Same(drawing, session.Pages[1].Content.Children[0]);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages.ContainsKey(2));
                Assert.True(session.Pages[2].IsRendered);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.Same(drawing, session.Pages[1].Content.Children[0]);
                var second = session.Pages[2].Content.Children[0];
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Same(second, session.Pages[2].Content.Children[0]);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages.ContainsKey(1));
                Assert.True(session.Pages[1].IsRendered);
                Assert.NotEmpty(session.Pages[1].Content.Children);
                Assert.Same(drawing, session.Pages[1].Content.Children[0]);
                Assert.True(session.Pages.ContainsKey(2));
                Assert.Same(second, session.Pages[2].Content.Children[0]);
                Assert.Equal(0, renders);
                Assert.Equal(0, session.FragmentReads);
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
    public void Letter_page_stays_on_the_vector_path()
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
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                Assert.True(surface.IsRendered);
                Assert.False(surface.IsBitmap);
                Assert.Equal(VectorPage.DipScale, surface.Scale);
                Assert.IsType<DrawingGroup>(surface.Content.Children[0]);
                Assert.Equal(0, surface.Dpi);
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
    public void Page_background_is_solid_white_to_the_page_edge()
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
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var size = session.PageSize(1);
                Assert.Equal(size, surface.Size);
                Assert.True(surface.Content.Bounds.Width < size.Width);
                Assert.True(surface.Content.Bounds.Height < size.Height);

                var pageView = new SurfacePageView();
                var root = new Grid();
                root.Children.Add(pageView);
                root.Measure(new Size(400, 500));
                root.Arrange(new Rect(0, 0, 400, 500));
                pageView.Measure(new Size(400, 500));
                pageView.Arrange(new Rect(0, 0, 400, 500));
                var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
                var pane = new DocumentPane(root, pageView, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.ShowFitted(session);
                pane.Page.UpdateLayout();

                var camera = pane.Page.Camera();
                var page = new Rect(camera.PanX, camera.PanY, size.Width * camera.Zoom, size.Height * camera.Zoom);
                var bitmap = new RenderTargetBitmap(400, 500, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(pane.Page);

                AssertWhite(bitmap, page.Left + 2, page.Top + 2);
                AssertWhite(bitmap, page.Right - 3, page.Top + 2);
                AssertWhite(bitmap, page.Left + 2, page.Bottom - 3);
                AssertWhite(bitmap, page.Right - 3, page.Bottom - 3);
                AssertWhite(bitmap, page.Left + (page.Width / 2), page.Top + 8);
                AssertTransparent(bitmap, 2, 2);
                AssertTransparent(bitmap, 397, 497);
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
    public void Non_letter_page_renders_as_a_bitmap()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(306, 792), page => page.AddText("Hello", 36, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var size = session.PageSize(1);
                Assert.True(surface.IsRendered);
                Assert.True(surface.IsBitmap);
                Assert.Equal(BitmapDpi.Default, surface.Dpi);
                var image = Assert.IsType<ImageDrawing>(surface.Content.Children[0]);
                Assert.DoesNotContain(surface.Content.Children, child => child is DrawingGroup);
                var bitmap = Assert.IsAssignableFrom<System.Windows.Media.Imaging.BitmapSource>(image.ImageSource);
                Assert.Equal((int)Math.Ceiling(size.Width / PdfUnits.DipPerInch * BitmapDpi.Default), bitmap.PixelWidth);
                var shown = surface.Content.Children[0];
                surface.SetZoom(1.5);
                surface.Pan(8, 16);
                Assert.Same(shown, surface.Content.Children[0]);
                Assert.Equal(1.5, surface.Transform.Value.M11);
                Assert.Equal(8, surface.Transform.Value.OffsetX);
                Assert.Equal(16, surface.Transform.Value.OffsetY);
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
    public void Landscape_letter_page_renders_as_a_bitmap()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(792, 612), page => page.AddText("Hello", 72, 400, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                Assert.True(surface.IsRendered);
                Assert.True(surface.IsBitmap);
                Assert.Equal(BitmapDpi.Default, surface.Dpi);
                Assert.IsType<ImageDrawing>(surface.Content.Children[0]);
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
    public void Turning_the_page_uses_the_document_mode()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Again", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.False(session.Pages[1].IsBitmap);
                Assert.IsType<DrawingGroup>(session.Pages[1].Content.Children[0]);

                var pane = Pane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages[2].IsRendered);
                Assert.False(session.Pages[2].IsBitmap);
                Assert.IsType<DrawingGroup>(session.Pages[2].Content.Children[0]);

                pane.Show(session, 3, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.True(session.Pages[3].IsRendered);
                Assert.False(session.Pages[3].IsBitmap);
                Assert.IsType<DrawingGroup>(session.Pages[3].Content.Children[0]);
                Assert.Equal(0, session.FragmentReads);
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
    public void Opening_a_new_document_uses_the_new_page_size()
    {
        var other = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var letter = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(306, 792), page => page.AddText("Hello", 36, 520, "Helvetica", 12))
                .Save(other);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(letter);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, other);
                Assert.True(session.Pages[1].IsBitmap);
                Assert.IsType<ImageDrawing>(session.Pages[1].Content.Children[0]);

                ViewerTestHost.Open(session, letter);
                Assert.True(session.Pages[1].IsRendered);
                Assert.False(session.Pages[1].IsBitmap);
                Assert.IsType<DrawingGroup>(session.Pages[1].Content.Children[0]);
                Assert.Equal(0, session.Pages[1].Dpi);
            });
        }
        finally
        {
            if (File.Exists(other))
            {
                File.Delete(other);
            }

            if (File.Exists(letter))
            {
                File.Delete(letter);
            }
        }
    }

    [Fact]
    public void Fragments_for_a_page_are_produced_once_and_reused()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.Equal(0, session.FragmentReads);
                var pane = Pane();
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                pane.Show(session, 2, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(0, session.FragmentReads);

                var first = ViewerTestHost.Await(session.FragmentsAsync(2));
                Assert.Equal(1, session.FragmentReads);
                Assert.NotEmpty(first);
                var again = ViewerTestHost.Await(session.FragmentsAsync(2));
                Assert.Same(first, again);
                Assert.Equal(1, session.FragmentReads);

                pane.ApplyTools(hand: false, select: false, text: true, zoom: false);
                ViewerTestHost.Until(() => session.FragmentReads == 1);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(2, session.FragmentReads);
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                Assert.Equal(2, session.FragmentReads);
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
    public void Rectangle_and_line_receive_their_tool_defaults()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var store = new UIPersistence(storePath);
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Rectangle)));
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            Assert.Equal(SurfaceStroke.FallbackColor, rectangleDefaults.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, rectangleDefaults.Thickness);
            Assert.Equal(SurfaceStroke.FallbackColor.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackThickness), Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Line)));
            var lineDefaults = LoadDefaults(storePath, SurfaceToolKind.Line);
            Assert.Equal(SurfaceStroke.FallbackColor.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Line)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackThickness), Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Line)));

            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                var rectStart = new Point(30, 40);
                var rectEnd = new Point(90, 120);
                surface.Attach(new RectangleTool(layer, surface.Overlay, rectangleDefaults));
                Draw(surface, rectStart, rectEnd);
                var rectangle = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                Assert.Equal(SurfaceStroke.FallbackColor, rectangle.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, rectangle.Thickness);
                AssertStroke(layer, 0, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);

                surface.Attach(new LineTool(layer, surface.Overlay, lineDefaults));
                Assert.Null(surface.Selected);
                var lineStart = new Point(140, 40);
                var lineEnd = new Point(220, 110);
                Draw(surface, lineStart, lineEnd);
                var line = Assert.IsType<LineMarkup>(layer.Items[1]);
                Assert.Equal(SurfaceStroke.FallbackColor, line.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, line.Thickness);
                AssertStroke(layer, 1, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);
                Assert.Equal(new Rect(rectStart, rectEnd), rectangle.Bounds);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void New_rectangle_uses_the_updated_tool_default_and_leaves_the_old_one()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            var lineDefaults = LoadDefaults(storePath, SurfaceToolKind.Line);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new RectangleTool(layer, surface.Overlay, rectangleDefaults));
                Draw(surface, new Point(20, 30), new Point(80, 90));
                var first = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                Assert.Equal(SurfaceStroke.FallbackColor, first.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, first.Thickness);

                SetColor(rectangleDefaults, Colors.Blue);
                SetThickness(rectangleDefaults, 6);
                Draw(surface, new Point(100, 30), new Point(160, 90));
                var second = Assert.IsType<RectangleMarkup>(layer.Items[1]);
                Assert.Equal(SurfaceStroke.FallbackColor, first.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, first.Thickness);
                Assert.Equal(Colors.Blue, second.Color);
                Assert.Equal(6, second.Thickness);
                AssertStroke(layer, 0, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);
                AssertStroke(layer, 1, Colors.Blue, 6);

                surface.Attach(new LineTool(layer, surface.Overlay, lineDefaults));
                Draw(surface, new Point(180, 40), new Point(240, 100));
                var line = Assert.IsType<LineMarkup>(layer.Items[2]);
                Assert.Equal(SurfaceStroke.FallbackColor, line.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, line.Thickness);
                Assert.Equal(Colors.Blue, second.Color);
                Assert.Equal(6, second.Thickness);
            });

            var reloaded = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            Assert.Equal(Colors.Blue, reloaded.Color);
            Assert.Equal(6, reloaded.Thickness);
            var lineReloaded = LoadDefaults(storePath, SurfaceToolKind.Line);
            Assert.Equal(SurfaceStroke.FallbackColor, lineReloaded.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, lineReloaded.Thickness);
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Selected_markup_color_edit_leaves_the_tool_default()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            var lineDefaults = LoadDefaults(storePath, SurfaceToolKind.Line);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new RectangleTool(layer, surface.Overlay, rectangleDefaults));
                Draw(surface, new Point(20, 30), new Point(80, 90));
                Draw(surface, new Point(100, 30), new Point(170, 100));
                var first = Assert.IsType<RectangleMarkup>(layer.Items[0]);
                var second = Assert.IsType<RectangleMarkup>(layer.Items[1]);
                var onFirst = new Point(40, 50);
                surface.Stop();
                surface.PointerDown(onFirst);
                Assert.Same(first, surface.Selected);
                Assert.True(surface.TryDisplayedStroke(rectangleDefaults, out var selectedColor, out var selectedThickness));
                Assert.Equal(first.Color, selectedColor);
                Assert.Equal(first.Thickness, selectedThickness);

                surface.UpdateStroke(first, Colors.Green, first.Thickness);
                Assert.Equal(Colors.Green, first.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, first.Thickness);
                Assert.Equal(SurfaceStroke.FallbackColor, second.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, second.Thickness);
                Assert.Equal(SurfaceStroke.FallbackColor, rectangleDefaults.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, rectangleDefaults.Thickness);
                AssertStroke(layer, 0, Colors.Green, SurfaceStroke.FallbackThickness);
                AssertStroke(layer, 1, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);
                Assert.True(surface.TryDisplayedStroke(rectangleDefaults, out var editedColor, out _));
                Assert.Equal(Colors.Green, editedColor);

                surface.PointerDown(new Point(8, 8));
                Assert.Null(surface.Selected);
                Assert.True(surface.TryDisplayedStroke(rectangleDefaults, out var toolColor, out var toolThickness));
                Assert.Equal(rectangleDefaults.Color, toolColor);
                Assert.Equal(rectangleDefaults.Thickness, toolThickness);
                Assert.Equal(Colors.Green, first.Color);

                surface.Attach(new LineTool(layer, surface.Overlay, lineDefaults));
                Assert.Null(surface.Selected);
                Assert.True(surface.TryDisplayedStroke(lineDefaults, out var lineColor, out var lineThickness));
                Assert.Equal(lineDefaults.Color, lineColor);
                Assert.Equal(lineDefaults.Thickness, lineThickness);
                Assert.Equal(Colors.Green, first.Color);
                Assert.Equal(SurfaceStroke.FallbackColor, second.Color);
            });

            var reloaded = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            Assert.Equal(SurfaceStroke.FallbackColor, reloaded.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, reloaded.Thickness);
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Tool_defaults_survive_a_new_document_session()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            SetColor(rectangleDefaults, Colors.Blue);
            SetThickness(rectangleDefaults, 4);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                surface.Attach(new RectangleTool(session.Markup, surface.Overlay, rectangleDefaults));
                Draw(surface, new Point(16, 18), new Point(70, 80));
                var created = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                Assert.Equal(Colors.Blue, created.Color);
                Assert.Equal(4, created.Thickness);
            });

            var reloaded = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            Assert.Equal(Colors.Blue, reloaded.Color);
            Assert.Equal(4, reloaded.Thickness);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                surface.Attach(new RectangleTool(session.Markup, surface.Overlay, reloaded));
                Draw(surface, new Point(24, 28), new Point(90, 96));
                var created = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                Assert.Equal(Colors.Blue, created.Color);
                Assert.Equal(4, created.Thickness);
                AssertStroke(session.Markup, 0, Colors.Blue, 4);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Text_box_measures_padding_draws_and_round_trips_edit()
    {
        ViewerTestHost.RunSta(() =>
        {
            var style = new SurfaceText(SurfaceText.FallbackFamily, SurfaceText.FallbackSize, SurfaceText.FallbackColor);
            var content = new TextContent("Hello\nWorld", style);
            var measured = content.Measure();
            var bare = BareText("Hello\nWorld", style.FontSize);
            var oneLine = BareText("Hello", style.FontSize);
            Assert.Equal(bare.WidthIncludingTrailingWhitespace + (TextContent.Padding * 2), measured.Width, 3);
            Assert.Equal(bare.Height + (TextContent.Padding * 2), measured.Height, 3);
            Assert.True(measured.Width > bare.WidthIncludingTrailingWhitespace);
            Assert.True(measured.Height > bare.Height);
            Assert.True(measured.Height > oneLine.Height + (TextContent.Padding * 2));

            var markup = new TextBoxMarkup(new Point(24, 36), new Point(240, 150), style);
            markup.Commit("Hello\nWorld");
            var drawn = new DrawingGroup();
            using (var context = drawn.Open())
            {
                markup.Draw(context);
            }

            Assert.True(ContainsGlyph(drawn));
            Assert.False(drawn.Bounds.IsEmpty);
            Assert.Equal("Hello\nWorld", markup.Text);

            var canvas = new Canvas();
            var window = new Window
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = 40,
                Top = 40,
                Width = 520,
                Height = 360,
                ShowInTaskbar = false,
                Content = canvas
            };
            window.Show();
            try
            {
                var cancelled = 0;
                string? committed = null;
                var placement = content.Placement(new Rect(12, 16, 220, 90));
                var editor = new SurfaceTextEditor(
                    canvas,
                    placement,
                    text =>
                    {
                        committed = text;
                        content.Commit(text);
                    },
                    () =>
                    {
                        cancelled++;
                        content.Cancel();
                    });
                editor.Draft = "ab";
                editor.Caret = 1;
                editor.HandleKey(Key.Enter, ModifierKeys.Shift);
                Assert.Equal("a\nb", Lines(editor.Draft));
                Assert.Null(committed);
                Assert.Equal(0, cancelled);
                editor.HandleKey(Key.Escape, ModifierKeys.None);
                Assert.Equal(1, cancelled);
                Assert.Null(committed);
                Assert.Equal("Hello\nWorld", content.Text);
                Assert.False(editor.IsOpen);

                editor = new SurfaceTextEditor(
                    canvas,
                    content.Placement(new Rect(12, 16, 220, 90)),
                    text =>
                    {
                        committed = text;
                        content.Commit(text);
                    },
                    () =>
                    {
                        cancelled++;
                        content.Cancel();
                    });
                editor.Draft = "One\nTwo";
                editor.HandleKey(Key.Enter, ModifierKeys.None);
                Assert.Equal("One\nTwo", committed);
                Assert.Equal("One\nTwo", content.Text);
                Assert.False(editor.IsOpen);

                var boxed = new TextContent(string.Empty, style);
                boxed.BeginEdit();
                var boxEscaped = 0;
                committed = null;
                editor = new SurfaceTextEditor(
                    canvas,
                    boxed.Placement(new Rect(12, 16, 220, 90)),
                    text =>
                    {
                        committed = text;
                        boxed.Commit(text);
                    },
                    boxed.Cancel,
                    escape: () => boxEscaped++,
                    textBox: true);
                Assert.Equal(Brushes.Transparent, Assert.IsType<TextBox>(canvas.Children[0]).Background);
                boxed.ApplyStyle(true, true, true, HorizontalAlignment.Center, VerticalAlignment.Bottom);
                editor.Apply(boxed.Placement(new Rect(12, 16, 220, 90)));
                var live = Assert.IsType<TextBox>(canvas.Children[0]);
                Assert.Equal(FontWeights.Bold, live.FontWeight);
                Assert.Equal(FontStyles.Italic, live.FontStyle);
                Assert.Equal(TextDecorations.Underline, live.TextDecorations);
                Assert.Equal(TextAlignment.Center, live.TextAlignment);
                Assert.Equal(VerticalAlignment.Bottom, live.VerticalContentAlignment);
                editor.Draft = "ab";
                editor.Caret = 1;
                editor.HandleKey(Key.Enter, ModifierKeys.None);
                Assert.Equal("a\nb", Lines(editor.Draft));
                Assert.Null(committed);
                Assert.Equal(0, boxEscaped);
                editor.HandleKey(Key.Escape, ModifierKeys.None);
                Assert.Equal(1, boxEscaped);
                Assert.Equal("a\nb", committed);
                Assert.Equal("a\nb", boxed.Text);
                Assert.False(editor.IsOpen);

                var typed = new TextContent(string.Empty, style);
                typed.BeginEdit();
                var escaped = 0;
                committed = null;
                editor = new SurfaceTextEditor(
                    canvas,
                    typed.Placement(new Rect(12, 16, 220, 90)),
                    text =>
                    {
                        committed = text;
                        typed.Commit(text);
                    },
                    typed.Cancel,
                    typewriter: true,
                    escape: () => escaped++);
                editor.Draft = "ab";
                editor.Caret = 1;
                editor.HandleKey(Key.Enter, ModifierKeys.None);
                Assert.Equal("a\nb", Lines(editor.Draft));
                Assert.Null(committed);
                Assert.Equal(0, escaped);
                editor.HandleKey(Key.Escape, ModifierKeys.None);
                Assert.Equal(1, escaped);
                Assert.Equal("a\nb", committed);
                Assert.Equal("a\nb", typed.Text);
                Assert.False(editor.IsOpen);

                var lost = new TextContent("Keep", style);
                lost.BeginEdit();
                var other = new Button { Content = "Other" };
                Canvas.SetLeft(other, 320);
                Canvas.SetTop(other, 24);
                canvas.Children.Add(other);
                var loss = new SurfaceTextEditor(
                    canvas,
                    lost.Placement(new Rect(12, 120, 180, 70)),
                    text => lost.Commit(text),
                    lost.Cancel);
                loss.Draft = "Typed";
                window.Activate();
                Assert.True(loss.Focus());
                Assert.True(other.Focus());
                ViewerTestHost.Until(() => lost.Text == "Typed");
                Assert.False(loss.IsOpen);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Text_box_tool_stamps_defaults_and_hides_adorners_while_editing()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var store = new UIPersistence(storePath);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            Assert.False(defaults.ShowsStroke);
            Assert.True(defaults.ShowsText);
            Assert.Equal(SurfaceText.FallbackFamily, defaults.FontFamily);
            Assert.Equal(SurfaceText.FallbackSize, defaults.FontSize);
            Assert.Equal(SurfaceText.FallbackColor, defaults.Color);
            Assert.Equal(SurfaceText.FallbackFamily, Read(store, SurfaceTextDefaults.FontFamilyKey(SurfaceToolKind.TextBox)));
            Assert.Equal(InvariantNumber.Text(SurfaceText.FallbackSize), Read(store, SurfaceTextDefaults.FontSizeKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(store, SurfaceTextDefaults.ColorKey(SurfaceToolKind.TextBox)));
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Rectangle)));
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                var content = surface.Content;
                surface.Attach(new TextBoxTool(layer, surface.Overlay, defaults));
                var start = new Point(40, 50);
                var end = new Point(240, 160);
                Draw(surface, start, end);
                var first = Assert.IsType<TextBoxMarkup>(Assert.Single(layer.Items));
                Assert.Equal(new Rect(start, end), first.Bounds);
                Assert.Equal(SurfaceText.FallbackFamily, first.FontFamily);
                Assert.Equal(SurfaceText.FallbackSize, first.FontSize);
                Assert.Equal(SurfaceText.FallbackColor, first.Color);
                Assert.True(surface.IsEditing);
                Assert.Empty(surface.Adorners.Children);
                Assert.Empty(surface.Overlay.Children);
                Assert.Same(first, surface.Selected);
                Assert.True(first.HitTest(new Point(80, 90)));
                Assert.False(first.HitTest(new Point(8, 8)));

                surface.CommitEdit("Hello\nWorld");
                Assert.False(surface.IsEditing);
                Assert.Equal("Hello\nWorld", first.Text);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(ContainsGlyph(layer.Marks));
                var measured = first.Content.Measure();
                var bare = BareText("Hello\nWorld", first.FontSize);
                Assert.Equal(bare.WidthIncludingTrailingWhitespace + (TextContent.Padding * 2), measured.Width, 3);
                Assert.Equal(bare.Height + (TextContent.Padding * 2), measured.Height, 3);

                Assert.True(surface.TryBeginEdit(new Point(80, 90)));
                Assert.True(surface.IsEditing);
                Assert.Empty(surface.Adorners.Children);
                surface.CancelEdit();
                Assert.False(surface.IsEditing);
                Assert.Equal("Hello\nWorld", first.Text);
                Assert.NotEmpty(surface.Adorners.Children);

                SetFontSize(defaults, 18);
                SetColor(defaults, Colors.Blue);
                var secondStart = new Point(260, 48);
                var secondEnd = new Point(420, 170);
                Draw(surface, secondStart, secondEnd);
                var second = Assert.IsType<TextBoxMarkup>(layer.Items[1]);
                Assert.Equal(SurfaceText.FallbackSize, first.FontSize);
                Assert.Equal(SurfaceText.FallbackColor, first.Color);
                Assert.Equal(18, second.FontSize);
                Assert.Equal(Colors.Blue, second.Color);
                Assert.Equal(SurfaceText.FallbackFamily, second.FontFamily);
                surface.CommitEdit("Two");
                surface.Stop();
                surface.PointerDown(new Point(300, 90));
                Assert.Same(second, surface.Selected);
                surface.UpdateText(second, 20, Colors.Green);
                surface.PointerUp(new Point(300, 90));
                Assert.Equal(20, second.FontSize);
                Assert.Equal(Colors.Green, second.Color);
                Assert.True(surface.TryBeginEdit(new Point(300, 90)));
                surface.CommitEdit(string.Empty);
                Assert.Single(layer.Items);
                Assert.Same(first, layer.Items[0]);
                Assert.Null(surface.Selected);
                Assert.False(surface.IsEditing);

                surface.Attach(new TextBoxTool(layer, surface.Overlay, defaults));
                Draw(surface, new Point(260, 48), new Point(420, 170));
                Assert.Equal(2, layer.Items.Count);
                surface.CommitEdit("   ");
                Assert.Single(layer.Items);
                Assert.Same(first, layer.Items[0]);
                Assert.Null(surface.Selected);
                Assert.False(surface.IsEditing);
                Assert.Equal(SurfaceText.FallbackSize, first.FontSize);
                Assert.Equal(SurfaceText.FallbackColor, first.Color);
                Assert.Equal(18, defaults.FontSize);
                Assert.Equal(Colors.Blue, defaults.Color);
                Assert.Same(content, surface.Content);
                Assert.NotEmpty(surface.Content.Children);
            });

            var reloaded = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            Assert.Equal(18, reloaded.FontSize);
            Assert.Equal(Colors.Blue, reloaded.Color);
            Assert.Equal(SurfaceText.FallbackFamily, reloaded.FontFamily);
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Typewriter_commits_text_at_the_insertion_point()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var textDefaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            SetFontSize(textDefaults, 16);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Typewriter);
            Assert.False(defaults.ShowsStroke);
            Assert.True(defaults.ShowsText);
            Assert.Equal(SurfaceText.FallbackSize, defaults.FontSize);
            Assert.Equal(SurfaceText.FallbackFamily, defaults.FontFamily);
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(new UIPersistence(storePath), SurfaceDefaults.ColorKey(SurfaceToolKind.Typewriter)));
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new TypewriterTool(layer, surface.Overlay, defaults));
                var insertion = new Point(90, 140);
                surface.PointerDown(insertion);
                Assert.Empty(layer.Items);
                Assert.True(surface.IsEditing);
                Assert.Empty(surface.Adorners.Children);
                var draft = Assert.IsType<TypewriterMarkup>(surface.Selected);
                Assert.Equal(insertion, draft.Insertion);
                Assert.Equal(SurfaceText.FallbackSize, draft.FontSize);
                Assert.Equal(SurfaceText.FallbackFamily, draft.FontFamily);
                Assert.True(surface.TryEditPlacement(out var emptyPlacement));
                var emptyLine = BareText("x", draft.FontSize);
                Assert.True(emptyPlacement.Bounds.Height >= emptyLine.Height);
                Assert.True(emptyPlacement.Bounds.Width >= draft.FontSize * 4);

                surface.CommitEdit("Hello\nThere");
                var markup = Assert.IsType<TypewriterMarkup>(Assert.Single(layer.Items));
                Assert.False(surface.IsEditing);
                Assert.Equal("Hello\nThere", markup.Text);
                Assert.Same(markup, surface.Selected);
                Assert.Equal(insertion, markup.Insertion);
                Assert.True(markup.Bounds.Top < insertion.Y);
                Assert.True(markup.Bounds.Bottom > insertion.Y);
                Assert.True(markup.Bounds.Left < insertion.X);
                Assert.True(markup.Bounds.Right > insertion.X);
                Assert.True(markup.HitTest(new Point(markup.Bounds.Left + (markup.Bounds.Width / 2), markup.Bounds.Top + (markup.Bounds.Height / 2))));
                Assert.False(markup.HitTest(new Point(8, 8)));
                Assert.True(ContainsGlyph(layer.Marks));
                Assert.NotEmpty(surface.Adorners.Children);

                Assert.True(surface.TryBeginEdit(new Point(insertion.X + 2, insertion.Y)));
                surface.CancelEdit();
                Assert.Equal("Hello\nThere", markup.Text);
                Assert.Equal(insertion, markup.Insertion);

                surface.PointerDown(new Point(200, 80));
                Assert.True(surface.IsEditing);
                surface.CommitEdit(string.Empty);
                Assert.Single(layer.Items);
                Assert.False(surface.IsEditing);
                Assert.Null(surface.Selected);

                surface.PointerDown(new Point(200, 80));
                Assert.True(surface.IsEditing);
                surface.CommitEdit("   ");
                Assert.Single(layer.Items);
                Assert.False(surface.IsEditing);
                Assert.Null(surface.Selected);

                var next = new Point(210, 90);
                surface.PointerDown(next);
                surface.CommitEdit("Next");
                Assert.Equal(2, layer.Items.Count);
                var second = Assert.IsType<TypewriterMarkup>(layer.Items[1]);
                Assert.Equal(next, second.Insertion);
                Assert.Equal("Next", second.Text);
                Assert.Same(second, surface.Selected);
                Assert.False(surface.Pending);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Callout_keeps_one_leader_and_rubber_bands_the_box()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Callout);
            Assert.False(defaults.ShowsStroke);
            Assert.True(defaults.ShowsText);
            Assert.Equal(SurfaceText.FallbackSize, defaults.FontSize);
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(new UIPersistence(storePath), SurfaceDefaults.ColorKey(SurfaceToolKind.Callout)));
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                var tip = new Point(40, 200);
                var boxOrigin = new Point(180, 60);
                surface.PointerDown(tip);
                surface.PointerUp(tip);
                Assert.Empty(layer.Items);
                surface.PointerMove(boxOrigin);
                Assert.NotEmpty(surface.Overlay.Children);

                surface.PointerDown(boxOrigin);
                surface.PointerMove(new Point(boxOrigin.X + 90, boxOrigin.Y + 70));
                surface.PointerUp(new Point(boxOrigin.X + 90, boxOrigin.Y + 70));
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(Assert.Single(layer.Items));
                Assert.Equal(1, callout.LeaderCount);
                Assert.Equal(tip, callout.LeaderTip(0));
                Assert.Equal(boxOrigin, callout.Box.TopLeft);
                Assert.Equal(SurfaceText.FallbackFamily, callout.FontFamily);
                Assert.Equal(SurfaceText.FallbackSize, callout.FontSize);
                Assert.True(surface.IsEditing);
                Assert.True(surface.IsBoxedEdit);
                Assert.False(ContainsGlyph(layer.Marks));
                Assert.Empty(surface.Adorners.Children);
                Assert.Empty(surface.Overlay.Children);
                var defaultSize = callout.Box.Size;
                Assert.True(defaultSize.Width > 0);
                Assert.True(defaultSize.Height > 0);
                Assert.NotEqual(90, defaultSize.Width);
                Assert.NotEqual(70, defaultSize.Height);

                surface.CommitEdit("Note");
                Assert.False(surface.IsEditing);
                Assert.Equal("Note", callout.Text);
                Assert.True(ContainsGlyph(layer.Marks));
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(surface.TryBeginEdit(new Point(callout.Box.Left + 8, callout.Box.Top + 8)));
                Assert.True(surface.IsEditing);
                Assert.False(ContainsGlyph(layer.Marks));
                surface.CancelEdit();
                Assert.False(surface.IsEditing);
                Assert.True(ContainsGlyph(layer.Marks));
                Assert.NotEmpty(surface.Adorners.Children);

                var added = new Point(30, 40);
                surface.BeginAddLeader();
                surface.PointerDown(added);
                surface.PointerUp(added);
                Assert.Equal(2, callout.LeaderCount);
                Assert.Equal(tip, callout.LeaderTip(0));
                Assert.Equal(added, callout.LeaderTip(1));

                Assert.True(surface.TryPrepareCalloutMenu(added, out var deleteLeader, out var deleteEnabled));
                Assert.True(deleteLeader);
                Assert.True(deleteEnabled);
                Assert.True(surface.DeletePreparedLeader());
                Assert.Equal(1, callout.LeaderCount);
                Assert.Equal(tip, callout.LeaderTip(0));

                Assert.True(surface.TryPrepareCalloutMenu(tip, out deleteLeader, out deleteEnabled));
                Assert.True(deleteLeader);
                Assert.False(deleteEnabled);
                Assert.False(callout.DeleteLeader(0));
                Assert.False(surface.DeletePreparedLeader());
                Assert.Equal(1, callout.LeaderCount);

                var beforeEnd = callout.LeaderEnd(0);
                var beforeBox = callout.Box;
                var center = new Point(beforeBox.Left + (beforeBox.Width / 2), beforeBox.Top + (beforeBox.Height / 2));
                var delta = new Vector(30, 12);
                surface.Stop();
                surface.PointerDown(center);
                surface.PointerMove(center + delta);
                surface.PointerUp(center + delta);
                Assert.Equal(tip, callout.LeaderTip(0));
                Assert.Equal(Rect.Offset(beforeBox, delta), callout.Box);
                Assert.NotEqual(beforeEnd, callout.LeaderEnd(0));
                Assert.True(callout.HitTest(center + delta));
                Assert.True(callout.HitTest(tip));

                var movedTip = new Point(tip.X + 14, tip.Y - 9);
                surface.PointerDown(tip);
                surface.PointerMove(movedTip);
                surface.PointerUp(movedTip);
                Assert.Equal(movedTip, callout.LeaderTip(0));
                Assert.Equal(Rect.Offset(beforeBox, delta), callout.Box);

                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                PlaceCallout(surface, new Point(300, 220), new Point(360, 90));
                Assert.Equal(2, layer.Items.Count);
                surface.CommitEdit(string.Empty);
                Assert.Same(callout, Assert.Single(layer.Items));
                Assert.Null(surface.Selected);
                Assert.False(surface.IsEditing);

                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                PlaceCallout(surface, new Point(300, 220), new Point(360, 90));
                surface.CommitEdit("   ");
                Assert.Same(callout, Assert.Single(layer.Items));
                Assert.Null(surface.Selected);

                SetFontSize(defaults, 18);
                defaults.SetCalloutAsync(defaults.Callout.WithFill(Colors.Yellow, 30)).GetAwaiter().GetResult();
                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                PlaceCallout(surface, new Point(300, 220), new Point(360, 90));
                var styled = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[1]);
                Assert.Equal(18, styled.FontSize);
                Assert.Equal(Colors.Yellow, styled.FillColor);
                Assert.Equal(30, styled.FillOpacity);
                Assert.Equal(defaultSize.Width * 18 / SurfaceText.FallbackSize, styled.Box.Width, 3);
                Assert.Equal(defaultSize.Height * 18 / SurfaceText.FallbackSize, styled.Box.Height, 3);
                surface.CommitEdit("Styled");
                Assert.Equal(2, layer.Items.Count);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Switching_pages_keeps_markups_on_their_pages()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                Assert.Equal(2, session.PageCount);
                Assert.Same(session.Pages[1], session.Page(1));
                Assert.False(session.Pages.ContainsKey(2));
                Assert.Throws<ArgumentOutOfRangeException>(() => session.Page(0));
                Assert.Throws<ArgumentOutOfRangeException>(() => session.Page(3));

                var first = session.Page(1);
                var second = session.Page(2);
                Assert.Same(session.Pages[2], second);
                Assert.Same(session.Markup, first.Layer);
                Assert.NotSame(session.Markup, second.Layer);
                var rectStart = new Point(30, 40);
                var rectEnd = new Point(120, 150);
                first.Attach(new RectangleTool(first.Layer, first.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));
                Draw(first, rectStart, rectEnd);
                var lineStart = new Point(40, 60);
                var lineEnd = new Point(180, 200);
                second.Attach(new LineTool(second.Layer, second.Overlay, LoadDefaults(storePath, SurfaceToolKind.Line)));
                Draw(second, lineStart, lineEnd);

                var rectangle = Assert.IsType<RectangleMarkup>(Assert.Single(session.Page(1).Layer.Items));
                var line = Assert.IsType<LineMarkup>(Assert.Single(session.Page(2).Layer.Items));
                Assert.Equal(new Rect(rectStart, rectEnd), rectangle.Bounds);
                Assert.Equal(lineStart, line.Start);
                Assert.Equal(lineEnd, line.End);
                Assert.Same(rectangle, Assert.Single(session.Markup.Items));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Save_then_load_restores_markups_on_their_pages()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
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
                ViewerTestHost.Open(session, path);
                var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
                SetColor(rectangleDefaults, Colors.Blue);
                SetThickness(rectangleDefaults, 4);
                var lineDefaults = LoadDefaults(storePath, SurfaceToolKind.Line);
                SetColor(lineDefaults, Colors.Green);
                SetThickness(lineDefaults, 2);
                var arrowDefaults = LoadDefaults(storePath, SurfaceToolKind.Arrow);
                SetColor(arrowDefaults, Colors.Purple);
                SetThickness(arrowDefaults, 5);
                var textDefaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
                SetFontSize(textDefaults, 18);
                SetColor(textDefaults, Colors.Navy);
                var typewriterDefaults = LoadDefaults(storePath, SurfaceToolKind.Typewriter);
                var calloutDefaults = LoadDefaults(storePath, SurfaceToolKind.Callout);
                var cloudDefaults = LoadDefaults(storePath, SurfaceToolKind.Cloud);
                SetColor(cloudDefaults, Colors.Orange);
                SetThickness(cloudDefaults, 3);

                var first = session.Page(1);
                var rectStart = new Point(30, 40);
                var rectEnd = new Point(120, 150);
                first.Attach(new RectangleTool(first.Layer, first.Overlay, rectangleDefaults));
                Draw(first, rectStart, rectEnd);
                var boxStart = new Point(160, 40);
                var boxEnd = new Point(360, 150);
                first.Attach(new TextBoxTool(first.Layer, first.Overlay, textDefaults));
                Draw(first, boxStart, boxEnd);
                first.CommitEdit("Hello\nWorld");
                var insertion = new Point(80, 220);
                first.Attach(new TypewriterTool(first.Layer, first.Overlay, typewriterDefaults));
                first.PointerDown(insertion);
                first.CommitEdit("Typed");
                first.Attach(new CloudTool(first.Layer, first.Overlay, cloudDefaults));
                PlaceCloud(first, new Point(40, 280), new Point(140, 280), new Point(90, 360));

                var second = session.Page(2);
                var lineStart = new Point(24, 36);
                var lineEnd = new Point(200, 120);
                second.Attach(new LineTool(second.Layer, second.Overlay, lineDefaults));
                Draw(second, lineStart, lineEnd);
                var arrowStart = new Point(40, 160);
                var arrowEnd = new Point(180, 200);
                second.Attach(new ArrowTool(second.Layer, second.Overlay, arrowDefaults));
                Draw(second, arrowStart, arrowEnd);
                var tip = new Point(40, 220);
                var boxOrigin = new Point(180, 40);
                var added = new Point(30, 80);
                second.Attach(new CalloutTool(second.Layer, second.Overlay, calloutDefaults));
                second.PointerDown(tip);
                second.PointerUp(tip);
                second.PointerDown(boxOrigin);
                second.PointerUp(boxOrigin);
                second.CommitEdit("Note");
                second.BeginAddLeader();
                second.PointerDown(added);
                second.PointerUp(added);

                var rectangle = Assert.IsType<RectangleMarkup>(first.Layer.Items[0]);
                var textBox = Assert.IsType<TextBoxMarkup>(first.Layer.Items[1]);
                var typewriter = Assert.IsType<TypewriterMarkup>(first.Layer.Items[2]);
                var cloud = Assert.IsType<CloudMarkup>(first.Layer.Items[3]);
                var line = Assert.IsType<LineMarkup>(second.Layer.Items[0]);
                var arrow = Assert.IsType<ArrowMarkup>(second.Layer.Items[1]);
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(second.Layer.Items[2]);
                var bookmark = session.Bookmarks[0];
                ViewerTestHost.Await(session.SaveAsync());

                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                Assert.Equal(2, loaded.PageCount);
                Assert.Equal(bookmark.Title, loaded.Bookmarks[0].Title);
                Assert.Equal(bookmark.Page, loaded.Bookmarks[0].Page);
                Assert.Equal(bookmark.Children.Count, loaded.Bookmarks[0].Children.Count);

                var loadedRectangle = Assert.IsType<RectangleMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedText = Assert.IsType<TextBoxMarkup>(loaded.Page(1).Layer.Items[1]);
                var loadedTypewriter = Assert.IsType<TypewriterMarkup>(loaded.Page(1).Layer.Items[2]);
                var loadedCloud = Assert.IsType<CloudMarkup>(loaded.Page(1).Layer.Items[3]);
                var loadedLine = Assert.IsType<LineMarkup>(loaded.Page(2).Layer.Items[0]);
                var loadedArrow = Assert.IsType<ArrowMarkup>(loaded.Page(2).Layer.Items[1]);
                var loadedCallout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(2).Layer.Items[2]);
                Assert.Equal(4, loaded.Page(1).Layer.Items.Count);
                Assert.Equal(3, loaded.Page(2).Layer.Items.Count);
                Assert.Equal(rectangle.Bounds, loadedRectangle.Bounds);
                Assert.Equal(Colors.Blue, loadedRectangle.Color);
                Assert.Equal(4, loadedRectangle.Thickness);
                Assert.Equal(textBox.Bounds, loadedText.Bounds);
                Assert.Equal(textBox.Text, loadedText.Text);
                Assert.Equal(textBox.FontFamily, loadedText.FontFamily);
                Assert.Equal(textBox.FontSize, loadedText.FontSize);
                Assert.Equal(textBox.Color, loadedText.Color);
                Assert.Equal(typewriter.Insertion, loadedTypewriter.Insertion);
                Assert.Equal(typewriter.Text, loadedTypewriter.Text);
                Assert.Equal(typewriter.FontFamily, loadedTypewriter.FontFamily);
                Assert.Equal(typewriter.FontSize, loadedTypewriter.FontSize);
                Assert.Equal(typewriter.Color, loadedTypewriter.Color);
                Assert.Equal(cloud.Vertices.Count, loadedCloud.Vertices.Count);
                Assert.Equal(cloud.Vertices[0], loadedCloud.Vertices[0]);
                Assert.Equal(cloud.Vertices[1], loadedCloud.Vertices[1]);
                Assert.Equal(cloud.Vertices[2], loadedCloud.Vertices[2]);
                Assert.Equal(Colors.Orange, loadedCloud.Color);
                Assert.Equal(3, loadedCloud.Thickness);
                Assert.Equal(line.Start, loadedLine.Start);
                Assert.Equal(line.End, loadedLine.End);
                Assert.Equal(Colors.Green, loadedLine.Color);
                Assert.Equal(2, loadedLine.Thickness);
                Assert.Equal(arrow.Start, loadedArrow.Start);
                Assert.Equal(arrow.End, loadedArrow.End);
                Assert.Equal(Colors.Purple, loadedArrow.Color);
                Assert.Equal(5, loadedArrow.Thickness);
                Assert.Equal(SurfaceStroke.FallbackArrowSize, loadedArrow.ArrowSize);
                Assert.Equal(callout.Box, loadedCallout.Box);
                Assert.Equal(callout.Text, loadedCallout.Text);
                Assert.Equal(callout.FontFamily, loadedCallout.FontFamily);
                Assert.Equal(callout.FontSize, loadedCallout.FontSize);
                Assert.Equal(callout.Color, loadedCallout.Color);
                Assert.Equal(callout.LeaderCount, loadedCallout.LeaderCount);
                Assert.Equal(callout.LeaderTip(0), loadedCallout.LeaderTip(0));
                Assert.Equal(callout.LeaderTip(1), loadedCallout.LeaderTip(1));
                Assert.Empty(loaded.Page(1).Layer.Items.OfType<LineMarkup>());
                Assert.Empty(loaded.Page(1).Layer.Items.OfType<ArrowMarkup>());
                Assert.Empty(loaded.Page(2).Layer.Items.OfType<RectangleMarkup>());
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Fit_box_keeps_multiline_text_inside_and_still_resizes()
    {
        var path = CreatePdf();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var style = new SurfaceText(SurfaceText.FallbackFamily, SurfaceText.FallbackSize, SurfaceText.FallbackColor);
                var text = "Hello\nWorld";
                var origin = new Point(2000, 48);
                var box = new TextBoxMarkup(origin, new Point(origin.X + 4, origin.Y + 4), style);
                box.Commit(text);
                surface.Layer.Add(box);
                surface.Layer.Rebuild();
                var inside = new Point(origin.X + 6, origin.Y + 6);
                Assert.True(box.HitTest(inside));
                Assert.True(surface.TryPrepareTextBoxMenu(inside));
                Assert.Same(box, surface.Selected);
                Assert.True(surface.FitPreparedBox());
                AssertTextFits(box.Content, box.Bounds, origin);

                var corner = new Point(box.Bounds.Right - 2, box.Bounds.Bottom - 2);
                Assert.True(box.HitsHandle(corner));
                var target = new Point(box.Bounds.Right + 24, box.Bounds.Bottom + 16);
                surface.PointerDown(corner);
                surface.PointerMove(target);
                surface.PointerUp(target);
                Assert.Equal(origin, box.Bounds.TopLeft);
                Assert.Equal(target, box.Bounds.BottomRight);
                Assert.Equal(text, box.Text);

                var tip = new Point(36, 36);
                var callout = PdfViewer.Surface.CalloutMarkup.Create(origin, tip, style, SurfaceCallout.Fallback);
                callout.Commit(text);
                surface.Layer.Add(callout);
                surface.Layer.Rebuild();
                Assert.True(surface.TryPrepareCalloutMenu(tip, out var deleteLeader, out _));
                Assert.True(deleteLeader);
                var untouched = callout.Box;
                Assert.False(surface.FitPreparedBox());
                Assert.Equal(untouched, callout.Box);

                var boxPoint = new Point(origin.X + 12, origin.Y + 12);
                Assert.True(callout.Box.Contains(boxPoint));
                Assert.True(surface.TryPrepareCalloutMenu(boxPoint, out deleteLeader, out _));
                Assert.False(deleteLeader);
                Assert.True(surface.FitPreparedBox());
                AssertTextFits(callout.Content, callout.Box, origin);
                Assert.Equal(tip, callout.LeaderTip(0));

                var calloutCorner = new Point(callout.Box.Right - 2, callout.Box.Bottom - 2);
                var calloutTarget = new Point(callout.Box.Right + 20, callout.Box.Bottom + 12);
                surface.PointerDown(calloutCorner);
                surface.PointerMove(calloutTarget);
                surface.PointerUp(calloutTarget);
                Assert.Equal(origin, callout.Box.TopLeft);
                Assert.Equal(calloutTarget, callout.Box.BottomRight);
                Assert.Equal(text, callout.Text);
                Assert.Equal(tip, callout.LeaderTip(0));
            });
        }
        finally
        {
            DeleteFile(path);
        }
    }

    [Fact]
    public void Cancel_stops_an_active_handle_drag_and_keeps_applied_geometry()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;

                surface.Attach(new LineTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Line)));
                Draw(surface, new Point(40, 40), new Point(160, 140));
                var line = Assert.IsType<LineMarkup>(layer.Items[0]);
                surface.Stop();
                var lineHandle = line.Start;
                var movedStart = lineHandle + new Vector(24, 16);
                var fixedEnd = line.End;
                surface.PointerDown(lineHandle);
                surface.PointerMove(movedStart);
                Assert.Equal(movedStart, line.Start);
                Assert.Equal(fixedEnd, line.End);
                Assert.False(surface.Cancel());
                surface.PointerMove(movedStart + new Vector(18, 12));
                Assert.Equal(movedStart, line.Start);
                Assert.Equal(fixedEnd, line.End);

                surface.Attach(new ArrowTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Arrow)));
                Draw(surface, new Point(200, 40), new Point(320, 140));
                var arrow = Assert.IsType<ArrowMarkup>(layer.Items[1]);
                surface.Stop();
                var arrowHandle = arrow.Start;
                var movedArrow = arrowHandle + new Vector(16, 20);
                var fixedArrowEnd = arrow.End;
                surface.PointerDown(arrowHandle);
                surface.PointerMove(movedArrow);
                Assert.Equal(movedArrow, arrow.Start);
                Assert.Equal(fixedArrowEnd, arrow.End);
                Assert.False(surface.Cancel());
                surface.PointerMove(movedArrow + new Vector(10, 8));
                Assert.Equal(movedArrow, arrow.Start);
                Assert.Equal(fixedArrowEnd, arrow.End);

                surface.Attach(new RectangleTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));
                Draw(surface, new Point(40, 180), new Point(140, 260));
                var rectangle = Assert.IsType<RectangleMarkup>(layer.Items[2]);
                surface.Stop();
                var rectHandle = new Point(rectangle.Bounds.Left + 2, rectangle.Bounds.Top + 2);
                var resizedHandle = new Point(rectHandle.X + 20, rectHandle.Y + 12);
                var opposite = rectangle.Bounds.BottomRight;
                surface.PointerDown(rectHandle);
                surface.PointerMove(resizedHandle);
                var resized = new Rect(resizedHandle, opposite);
                Assert.Equal(resized, rectangle.Bounds);
                Assert.False(surface.Cancel());
                surface.PointerMove(resizedHandle + new Vector(14, 10));
                Assert.Equal(resized, rectangle.Bounds);

                surface.Attach(new CloudTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Cloud)));
                PlaceCloud(surface, new Point(180, 180), new Point(280, 180), new Point(230, 260));
                var cloud = Assert.IsType<CloudMarkup>(layer.Items[3]);
                surface.Stop();
                var vertex = cloud.Vertices[1];
                var movedVertex = vertex + new Vector(-8, 16);
                var fixedFirst = cloud.Vertices[0];
                var fixedThird = cloud.Vertices[2];
                surface.PointerDown(vertex);
                surface.PointerMove(movedVertex);
                Assert.Equal(movedVertex, cloud.Vertices[1]);
                Assert.False(surface.Cancel());
                surface.PointerMove(movedVertex + new Vector(12, 6));
                Assert.Equal(fixedFirst, cloud.Vertices[0]);
                Assert.Equal(movedVertex, cloud.Vertices[1]);
                Assert.Equal(fixedThird, cloud.Vertices[2]);

                surface.Attach(new TextBoxTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.TextBox)));
                Draw(surface, new Point(40, 300), new Point(160, 380));
                var box = Assert.IsType<TextBoxMarkup>(layer.Items[4]);
                surface.CommitEdit("Box");
                surface.Stop();
                var boxHandle = new Point(box.Bounds.Right - 2, box.Bounds.Bottom - 2);
                var boxTarget = new Point(box.Bounds.Right + 24, box.Bounds.Bottom + 16);
                var boxOrigin = box.Bounds.TopLeft;
                surface.PointerDown(boxHandle);
                surface.PointerMove(boxTarget);
                Assert.Equal(boxOrigin, box.Bounds.TopLeft);
                Assert.Equal(boxTarget, box.Bounds.BottomRight);
                Assert.False(surface.Cancel());
                surface.PointerMove(boxTarget + new Vector(12, 8));
                Assert.Equal(boxOrigin, box.Bounds.TopLeft);
                Assert.Equal(boxTarget, box.Bounds.BottomRight);

                surface.Attach(new CalloutTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Callout)));
                PlaceCallout(surface, new Point(220, 320), new Point(280, 300));
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[5]);
                surface.CommitEdit("Callout");
                surface.Stop();
                var calloutHandle = new Point(callout.Box.Right - 2, callout.Box.Bottom - 2);
                var calloutTarget = new Point(callout.Box.Right + 20, callout.Box.Bottom + 12);
                var calloutOrigin = callout.Box.TopLeft;
                var tip = callout.LeaderTip(0);
                surface.PointerDown(calloutHandle);
                surface.PointerMove(calloutTarget);
                Assert.Equal(calloutOrigin, callout.Box.TopLeft);
                Assert.Equal(calloutTarget, callout.Box.BottomRight);
                Assert.False(surface.Cancel());
                surface.PointerMove(calloutTarget + new Vector(10, 8));
                Assert.Equal(calloutOrigin, callout.Box.TopLeft);
                Assert.Equal(calloutTarget, callout.Box.BottomRight);
                Assert.Equal(tip, callout.LeaderTip(0));

                var stampDirectory = Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var library = new StampLibrary(stampDirectory);
                    var source = StampSource.Import(library, "Mark", PaddedPng());
                    surface.Attach(new StampTool(layer, surface.Overlay, source));
                    var stampClick = new Point(360, 80);
                    surface.PointerDown(stampClick);
                    surface.PointerUp(stampClick);
                    var stamp = Assert.IsType<Surface.StampMarkup>(layer.Items[6]);
                    surface.Stop();
                    var stampHandle = stamp.Bounds.TopLeft;
                    var stampTarget = new Point(stamp.Bounds.Left + 10, stamp.Bounds.Top + 6);
                    var stampOpposite = stamp.Bounds.BottomRight;
                    surface.PointerDown(stampHandle);
                    surface.PointerMove(stampTarget);
                    Assert.Equal(new Rect(stampTarget, stampOpposite), stamp.Bounds);
                    Assert.False(surface.Cancel());
                    surface.PointerMove(stampTarget + new Vector(8, 8));
                    Assert.Equal(new Rect(stampTarget, stampOpposite), stamp.Bounds);

                    var stampCenter = SurfaceRotation.Center(stamp.Bounds);
                    var stampRotate = SurfaceHandle.RotateCenter(stamp.Bounds);
                    var stampTurned = new Point(stampCenter.X + (stampCenter.Y - stampRotate.Y), stampCenter.Y);
                    surface.PointerDown(stampRotate);
                    surface.PointerMove(stampTurned);
                    Assert.Equal(90, stamp.Angle, 3);
                    Assert.False(surface.Cancel());
                    surface.PointerMove(stampTurned + new Vector(12, 0));
                    Assert.Equal(90, stamp.Angle, 3);
                }
                finally
                {
                    if (Directory.Exists(stampDirectory))
                    {
                        Directory.Delete(stampDirectory, true);
                    }
                }

                surface.Stop();
                var completeHandle = line.End;
                var completeStart = line.Start;
                var completeEnd = completeHandle + new Vector(8, -6);
                surface.PointerDown(completeHandle);
                surface.PointerMove(completeEnd);
                surface.PointerUp(completeEnd);
                Assert.Equal(completeStart, line.Start);
                Assert.Equal(completeEnd, line.End);
                surface.PointerMove(completeEnd + new Vector(20, 20));
                Assert.Equal(completeStart, line.Start);
                Assert.Equal(completeEnd, line.End);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Cancel_stops_an_active_markup_move_and_callout_tip_drag()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;

                surface.Attach(new RectangleTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Rectangle)));
                Draw(surface, new Point(40, 50), new Point(140, 180));
                var rectangle = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                surface.Stop();
                var origin = new Point(90, 110);
                var moved = origin + new Vector(30, 20);
                var movedBounds = Rect.Offset(rectangle.Bounds, new Vector(30, 20));
                surface.PointerDown(origin);
                surface.PointerMove(moved);
                Assert.Equal(movedBounds, rectangle.Bounds);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.False(surface.Cancel());
                Assert.Equal(movedBounds, rectangle.Bounds);
                Assert.Empty(surface.Overlay.Children);
                surface.PointerMove(moved + new Vector(18, 12));
                Assert.Equal(movedBounds, rectangle.Bounds);

                var complete = moved + new Vector(8, -6);
                var completeBounds = Rect.Offset(movedBounds, new Vector(8, -6));
                surface.PointerDown(moved);
                surface.PointerMove(complete);
                surface.PointerUp(complete);
                Assert.Equal(completeBounds, rectangle.Bounds);
                surface.PointerMove(complete + new Vector(20, 20));
                Assert.Equal(completeBounds, rectangle.Bounds);

                surface.Attach(new CalloutTool(layer, surface.Overlay, LoadDefaults(storePath, SurfaceToolKind.Callout)));
                PlaceCallout(surface, new Point(220, 320), new Point(280, 300));
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[1]);
                surface.CommitEdit("Callout");
                surface.Stop();
                var tip = callout.LeaderTip(0);
                var box = callout.Box;
                var movedTip = tip + new Vector(14, -9);
                surface.PointerDown(tip);
                surface.PointerMove(movedTip);
                Assert.Equal(movedTip, callout.LeaderTip(0));
                Assert.Equal(box, callout.Box);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.False(surface.Cancel());
                Assert.Equal(movedTip, callout.LeaderTip(0));
                Assert.Equal(box, callout.Box);
                Assert.Empty(surface.Overlay.Children);
                surface.PointerMove(movedTip + new Vector(12, 8));
                Assert.Equal(movedTip, callout.LeaderTip(0));
                Assert.Equal(box, callout.Box);

                var completedTip = movedTip + new Vector(6, 4);
                surface.PointerDown(movedTip);
                surface.PointerMove(completedTip);
                surface.PointerUp(completedTip);
                Assert.Equal(completedTip, callout.LeaderTip(0));
                Assert.Equal(box, callout.Box);
                surface.PointerMove(completedTip + new Vector(16, 10));
                Assert.Equal(completedTip, callout.LeaderTip(0));
                Assert.Equal(box, callout.Box);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Callout_fill_defaults_to_transparent_and_edits_one_callout()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var store = new UIPersistence(storePath);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Callout);
            Assert.True(defaults.ShowsCallout);
            Assert.False(defaults.ShowsStroke);
            Assert.True(defaults.ShowsText);
            Assert.Equal(Colors.Transparent, defaults.Callout.Fill);
            Assert.Equal(0, defaults.Callout.FillOpacity);
            Assert.Equal(SurfaceStroke.FallbackColor, defaults.Callout.Border);
            Assert.Equal(Colors.Black, defaults.Callout.Text);
            Assert.Equal(Colors.Transparent.ToString(), Read(store, SurfaceCalloutDefaults.FillColorKey));
            Assert.Equal(InvariantNumber.Text(0), Read(store, SurfaceCalloutDefaults.FillOpacityKey));
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Callout)));
            Assert.Equal(InvariantNumber.Text(SurfaceCallout.FallbackThickness), Read(store, SurfaceCalloutDefaults.ThicknessKey));

            var typewriter = LoadDefaults(storePath, SurfaceToolKind.Typewriter);
            Assert.False(typewriter.ShowsStroke);
            Assert.False(typewriter.ShowsCallout);
            Assert.True(typewriter.ShowsText);
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Typewriter)));
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.Typewriter)));

            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var layer = surface.Layer;
                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                PlaceCallout(surface, new Point(40, 200), new Point(180, 40));
                surface.CommitEdit("One");
                PlaceCallout(surface, new Point(40, 420), new Point(180, 260));
                surface.CommitEdit("Two");
                var first = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[0]);
                var second = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[1]);
                Assert.Equal(Colors.Transparent, first.FillColor);
                Assert.Equal(0, first.FillOpacity);
                Assert.False(HasFill(layer.Marks, Colors.Blue, 40));
                var border = first.BorderColor;
                var textColor = first.Color;
                var select = new Point(first.Box.Left + 20, first.Box.Top + 16);
                surface.Stop();
                surface.PointerDown(select);
                surface.PointerUp(select);
                Assert.Same(first, surface.Selected);
                Assert.True(surface.TryBeginEdit(select));
                Assert.True(surface.IsEditing);
                surface.UpdateCallout(first, first.Appearance.WithFill(Colors.Blue, 40));
                Assert.True(surface.IsEditing);
                Assert.True(HasFill(layer.Marks, Colors.Blue, 40));
                surface.CommitEdit("One");
                Assert.False(surface.IsEditing);
                surface.PointerDown(select);
                surface.PointerUp(select);
                Assert.Same(first, surface.Selected);
                surface.UpdateCallout(first, first.Appearance.WithFill(Colors.Blue, 40));
                Assert.Equal(Colors.Blue, first.FillColor);
                Assert.Equal(40, first.FillOpacity);
                Assert.Equal(border, first.BorderColor);
                Assert.Equal(textColor, first.Color);
                Assert.Equal(Colors.Transparent, second.FillColor);
                Assert.Equal(0, second.FillOpacity);
                Assert.Equal(Colors.Transparent, defaults.Callout.Fill);
                Assert.Equal(0, defaults.Callout.FillOpacity);
                Assert.True(HasFill(layer.Marks, Colors.Blue, 40));

                defaults.SetCalloutAsync(defaults.Callout.WithFill(Colors.Green, 25)).GetAwaiter().GetResult();
                surface.Attach(new CalloutTool(layer, surface.Overlay, defaults));
                PlaceCallout(surface, new Point(360, 200), new Point(480, 40));
                surface.CommitEdit("Three");
                var third = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[2]);
                Assert.Equal(Colors.Green, third.FillColor);
                Assert.Equal(25, third.FillOpacity);
                Assert.Equal(Colors.Blue, first.FillColor);
                Assert.Equal(40, first.FillOpacity);
                Assert.Equal(Colors.Transparent, second.FillColor);
                Assert.Equal(Colors.Green, defaults.Callout.Fill);
                Assert.Equal(25, defaults.Callout.FillOpacity);

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedFirst = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedSecond = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(1).Layer.Items[1]);
                var loadedThird = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(1).Layer.Items[2]);
                Assert.Equal(Colors.Blue, loadedFirst.FillColor);
                Assert.Equal(40, loadedFirst.FillOpacity);
                Assert.Equal(border, loadedFirst.BorderColor);
                Assert.Equal(textColor, loadedFirst.Color);
                Assert.Equal(Colors.Transparent, loadedSecond.FillColor);
                Assert.Equal(0, loadedSecond.FillOpacity);
                Assert.Equal(Colors.Green, loadedThird.FillColor);
                Assert.Equal(25, loadedThird.FillOpacity);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Imported_png_places_a_stamp_that_hits_and_moves()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        var directory = Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"));
        try
        {
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Stamp);
            Assert.False(defaults.ShowsStroke);
            Assert.False(defaults.ShowsText);
            Assert.False(defaults.ShowsCallout);
            Assert.Equal(string.Empty, Read(new UIPersistence(storePath), SurfaceDefaults.ColorKey(SurfaceToolKind.Stamp)));
            Assert.Equal(string.Empty, Read(new UIPersistence(storePath), SurfaceDefaults.ThicknessKey(SurfaceToolKind.Stamp)));

            ViewerTestHost.RunSta(() =>
            {
                var library = new StampLibrary(directory);
                var source = StampSource.Import(library, "Mark", PaddedPng());
                var stored = Assert.Single(library.Load());
                Assert.Equal("Mark", stored.Name);
                Assert.StartsWith("%PDF", Encoding.ASCII.GetString(stored.Pdf.AsSpan(0, 4)), StringComparison.Ordinal);

                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var layer = surface.Layer;
                surface.Attach(new StampTool(layer, surface.Overlay, source));
                var click = new Point(160, 140);
                var secondClick = new Point(420, 300);
                surface.PointerMove(click);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.Empty(layer.Items);
                surface.PointerDown(click);
                surface.PointerUp(click);
                Assert.Empty(surface.Overlay.Children);
                var stamp = Assert.IsType<Surface.StampMarkup>(Assert.Single(layer.Items));
                Assert.Same(stamp, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(stamp.Bounds.Width < 70, $"width {stamp.Bounds.Width}");
                Assert.True(stamp.Bounds.Height < 70, $"height {stamp.Bounds.Height}");
                Assert.True(stamp.Bounds.Width > 16 && stamp.Bounds.Height > 16, $"{stamp.Bounds.Width}x{stamp.Bounds.Height}");
                var center = new Point(stamp.Bounds.Left + (stamp.Bounds.Width / 2), stamp.Bounds.Top + (stamp.Bounds.Height / 2));
                Assert.Equal(click.X, center.X, 3);
                Assert.Equal(click.Y, center.Y, 3);
                Assert.Same(stamp, layer.HitTest(click));
                Assert.Null(layer.HitTest(new Point(8, 8)));
                Assert.IsType<ImageDrawing>(Assert.Single(layer.Marks.Children));
                Assert.False(stamp.HitsHandle(click));

                surface.PointerDown(secondClick);
                surface.PointerUp(secondClick);
                Assert.Equal(2, layer.Items.Count);
                var second = Assert.IsType<Surface.StampMarkup>(layer.Items[1]);
                Assert.Same(second, surface.Selected);
                Assert.Same(second, layer.HitTest(secondClick));
                Assert.Same(stamp, layer.HitTest(click));

                surface.Stop();
                surface.PointerDown(click);
                Assert.Same(stamp, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.True(surface.Adorners.Bounds.Contains(click));
                var before = stamp.Bounds;
                var delta = new Vector(24, 16);
                surface.PointerMove(click + delta);
                surface.PointerUp(click + delta);
                Assert.Equal(Rect.Offset(before, delta), stamp.Bounds);
                Assert.True(stamp.HitTest(click + delta));
                Assert.False(stamp.HitTest(click));
                Assert.Same(second, layer.HitTest(secondClick));

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedFirst = Assert.IsType<Surface.StampMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedSecond = Assert.IsType<Surface.StampMarkup>(loaded.Page(1).Layer.Items[1]);
                Assert.Equal(stamp.Bounds, loadedFirst.Bounds);
                Assert.Equal(second.Bounds, loadedSecond.Bounds);
                Assert.True(loadedFirst.HitTest(click + delta));
                Assert.True(loadedSecond.HitTest(secondClick));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Stamp_preview_resize_and_rotate_use_handles()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        var directory = Path.Combine(Path.GetTempPath(), "csi-stamps-" + Guid.NewGuid().ToString("N"));
        try
        {
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var layer = surface.Layer;
                surface.Attach(new StampTool(layer, surface.Overlay, null));
                surface.PointerMove(new Point(160, 140));
                surface.PointerDown(new Point(160, 140));
                surface.PointerUp(new Point(160, 140));
                Assert.Empty(layer.Items);
                Assert.Empty(surface.Overlay.Children);
                Assert.Null(surface.Selected);

                var library = new StampLibrary(directory);
                var source = StampSource.Import(library, "Mark", PaddedPng());
                surface.Attach(new StampTool(layer, surface.Overlay, source));
                var hover = new Point(180, 160);
                surface.PointerMove(hover);
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.Empty(layer.Items);
                surface.PointerDown(hover);
                surface.PointerUp(hover);
                var stamp = Assert.IsType<Surface.StampMarkup>(Assert.Single(layer.Items));
                Assert.Same(stamp, surface.Selected);
                Assert.Equal(0, stamp.Angle);
                surface.Stop();

                var outer = new Point(stamp.Bounds.Left - 2, stamp.Bounds.Top - 2);
                Assert.True(stamp.HitsHandle(outer));
                Assert.True(stamp.HitTest(outer));
                Assert.Same(stamp, layer.HitTest(outer));
                var rotate = SurfaceHandle.RotateCenter(stamp.Bounds);
                Assert.True(stamp.HitsHandle(rotate));
                Assert.True(stamp.HitTest(rotate));
                Assert.Same(stamp, layer.HitTest(rotate));
                Assert.True(stamp.HitTest(new Point(rotate.X + 3, rotate.Y + 3)));

                var opposite = stamp.Bounds.BottomRight;
                var resizedHandle = new Point(stamp.Bounds.Left + 12, stamp.Bounds.Top + 8);
                surface.PointerDown(stamp.Bounds.TopLeft);
                Assert.Same(stamp, surface.Selected);
                surface.PointerMove(resizedHandle);
                Assert.Equal(new Rect(resizedHandle, opposite), stamp.Bounds);
                surface.PointerUp(resizedHandle);
                Assert.Equal(opposite, stamp.Bounds.BottomRight);
                Assert.Same(stamp, surface.Selected);

                var center = SurfaceRotation.Center(stamp.Bounds);
                var rest = SurfaceHandle.RotateCenter(stamp.Bounds);
                var turned = new Point(center.X + (center.Y - rest.Y), center.Y);
                surface.PointerDown(rest);
                surface.PointerMove(turned);
                Assert.Equal(90, stamp.Angle, 3);
                surface.PointerUp(turned);
                Assert.Equal(90, stamp.Angle, 3);
                Assert.Same(stamp, surface.Selected);
                var visual = SurfaceRotation.Rotate(stamp.Bounds.TopLeft, center, stamp.Angle);
                Assert.True(stamp.HitTest(SurfaceRotation.Center(stamp.Bounds)));
                Assert.True(stamp.HitsHandle(SurfaceRotation.Rotate(stamp.Bounds.TopLeft, center, stamp.Angle)));
                Assert.Same(stamp, layer.HitTest(visual));
                var rotatedHandle = SurfaceRotation.Rotate(SurfaceHandle.RotateCenter(stamp.Bounds), center, stamp.Angle);
                Assert.True(stamp.HitsHandle(rotatedHandle));
                Assert.Same(stamp, layer.HitTest(rotatedHandle));

                var beforeMove = stamp.Bounds;
                var body = SurfaceRotation.Center(stamp.Bounds);
                var delta = new Vector(18, 10);
                surface.PointerDown(body);
                surface.PointerMove(body + delta);
                surface.PointerUp(body + delta);
                Assert.Equal(Rect.Offset(beforeMove, delta), stamp.Bounds);
                Assert.Equal(90, stamp.Angle, 3);

                surface.PointerDown(new Point(8, 8));
                Assert.Null(surface.Selected);
                Assert.Empty(surface.Adorners.Children);

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedStamp = Assert.IsType<Surface.StampMarkup>(Assert.Single(loaded.Page(1).Layer.Items));
                Assert.Equal(stamp.Bounds, loadedStamp.Bounds);
                Assert.Equal(stamp.Angle, loadedStamp.Angle, 3);
                Assert.True(loadedStamp.HitTest(SurfaceRotation.Center(loadedStamp.Bounds)));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Highlight_drag_uses_one_rectangle_per_line()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                    page.AddText("Next", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            var markupSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightMarkup.cs");
            var bandsSource = RepoFile("src/Libs/PdfViewer/Surface/BandList.cs");
            Assert.Contains("PageFragment", toolSource, StringComparison.Ordinal);
            Assert.Contains("HighlightBand.Lines", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("HighlightBand.Covers", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("HighlightBand.Cover(", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("PageDrawing", toolSource, StringComparison.Ordinal);
            Assert.Contains("BandList", markupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("Rect.Union", markupSource, StringComparison.Ordinal);
            AssertNoCharacterBoxApi(toolSource);
            AssertNoCharacterBoxApi(markupSource);
            AssertNoCharacterBoxApi(bandsSource);

            var store = new UIPersistence(storePath);
            Assert.Equal(string.Empty, Read(store, SurfaceHighlightDefaults.ColorKey));
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Highlight)));
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            Assert.True(defaults.ShowsHighlight);
            Assert.False(defaults.ShowsStroke);
            Assert.False(defaults.ShowsText);
            Assert.False(defaults.ShowsCallout);
            Assert.Equal(Colors.Yellow, defaults.Color);
            Assert.Equal(Colors.Yellow.ToString(), Read(store, SurfaceHighlightDefaults.ColorKey));
            Assert.Equal(string.Empty, Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Highlight)));

            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(3, fragments.Count);
                var hello = fragments[0];
                var world = fragments[1];
                var next = fragments[2];
                Assert.Equal("Hello", hello.Text);
                Assert.Equal("World", world.Text);
                Assert.Equal("Next", next.Text);
                Assert.Equal(hello.LineBox, world.LineBox);
                Assert.NotEqual(hello.Bounds, hello.LineBox);
                Assert.NotEqual(hello.LineBox, next.LineBox);

                var surface = session.Page(1);
                var layer = surface.Layer;
                surface.Attach(new HighlightTool(layer, surface.BandPreview, defaults, fragments));
                Draw(surface, Center(hello.Bounds), Center(world.Bounds));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(layer.Items));
                Assert.Same(highlight, surface.Selected);
                Assert.NotEmpty(surface.Adorners.Children);
                Assert.Equal(Colors.Yellow, highlight.Color);
                var line = Assert.Single(highlight.Bands);
                AssertLineBand(line, hello, world);
                Assert.Equal(hello.LineBox, line);
                Assert.Equal(line, highlight.Bounds);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                AssertFilledBands(layer, highlight);
                Assert.NotEmpty(surface.Content.Children);
                Assert.True(highlight.HitTest(Center(hello.Bounds)));
                Assert.True(highlight.HitTest(Center(world.Bounds)));
                Assert.False(highlight.HitTest(Center(next.Bounds)));
                Assert.False(highlight.HitsHandle(Center(hello.Bounds)));
                var gap = new Point((hello.Bounds.Right + world.Bounds.Left) / 2, Center(hello.Bounds).Y);
                if (line.Contains(gap) && !hello.Bounds.Contains(gap) && !world.Bounds.Contains(gap))
                {
                    Assert.True(highlight.HitTest(gap));
                }

                surface.Stop();
                surface.PointerDown(Center(line));
                Assert.Same(highlight, surface.Selected);
                var adorners = Assert.IsType<GeometryDrawing>(Assert.Single(surface.Adorners.Children));
                Assert.Equal(highlight.Bounds, Assert.IsType<RectangleGeometry>(adorners.Geometry).Rect);
                var shifted = Center(line) + new Vector(36, 24);
                surface.PointerMove(shifted);
                surface.PointerUp(shifted);
                AssertLineBand(Assert.Single(highlight.Bands), hello, world);
                Assert.Single(layer.Items);

                surface.UpdateHighlight(highlight, Colors.Blue);
                Assert.Equal(Colors.Blue, highlight.Color);
                Assert.Equal(Colors.Yellow, defaults.Color);
                AssertFilledBands(layer, highlight);

                SetColor(defaults, Colors.Orange);
                surface.Attach(new HighlightTool(layer, surface.BandPreview, defaults, fragments));
                Draw(surface, new Point(next.Bounds.Left, Center(next.Bounds).Y), new Point(next.Bounds.Right, Center(next.Bounds).Y));
                var second = Assert.IsType<HighlightMarkup>(layer.Items[1]);
                Assert.Same(second, surface.Selected);
                Assert.Equal(Colors.Orange, second.Color);
                AssertGlyphBand(next, Assert.Single(second.Bands));
                Assert.Equal(Colors.Blue, highlight.Color);
                Assert.False(second.HitTest(Center(hello.Bounds)));

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedFirst = Assert.IsType<HighlightMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedSecond = Assert.IsType<HighlightMarkup>(loaded.Page(1).Layer.Items[1]);
                Assert.Equal<Rect>(highlight.Bands, loadedFirst.Bands);
                Assert.Equal(Colors.Blue, loadedFirst.Color);
                Assert.Equal<Rect>(second.Bands, loadedSecond.Bands);
                Assert.Equal(Colors.Orange, loadedSecond.Color);
                loaded.Page(1).PointerDown(Center(Assert.Single(loadedFirst.Bands)));
                Assert.Same(loadedFirst, loaded.Page(1).Selected);
                Assert.True(loaded.Page(1).DeleteSelected());
                Assert.Null(loaded.Page(1).Selected);
                var remaining = Assert.IsType<HighlightMarkup>(Assert.Single(loaded.Page(1).Layer.Items));
                Assert.Equal<Rect>(loadedSecond.Bands, remaining.Bands);
                Assert.Empty(loaded.Page(1).Adorners.Children);

                var loadedFragments = ViewerTestHost.Await(loaded.FragmentsAsync(1));
                var loadedHello = loadedFragments[0];
                var loadedWorld = loadedFragments[1];
                var loadedNext = loadedFragments[2];
                loaded.Page(1).Attach(new HighlightTool(loaded.Page(1).Layer, loaded.Page(1).BandPreview, defaults, loadedFragments));
                Draw(loaded.Page(1), new Point(loadedHello.Bounds.Left, Center(loadedHello.Bounds).Y), new Point(loadedWorld.Bounds.Right, Center(loadedNext.Bounds).Y));
                var across = Assert.IsType<HighlightMarkup>(loaded.Page(1).Layer.Items[1]);
                Assert.Equal(2, across.Bands.Count);
                AssertLineBand(across.Bands[0], loadedHello, loadedWorld);
                AssertLineBand(across.Bands[1], loadedNext);
                Assert.NotEqual(across.Bands[0].Width, across.Bands[1].Width);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_near_zero_or_empty_drag_keeps_the_tool_active()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));

                var click = Center(hello.Bounds);
                surface.PointerDown(click);
                surface.PointerUp(click);
                Assert.Empty(surface.Layer.Items);
                Assert.False(surface.Pending);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);

                surface.PointerDown(new Point(20, 20));
                surface.PointerMove(new Point(40, 40));
                surface.PointerUp(new Point(40, 40));
                Assert.Empty(surface.Layer.Items);
                Assert.False(surface.Pending);

                surface.PointerDown(click);
                Assert.True(surface.Pending);
                surface.Cancel();
                Assert.False(surface.Pending);
                Assert.Empty(surface.Layer.Items);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);

                Draw(surface, new Point(hello.Bounds.Left, click.Y), new Point(hello.Bounds.Right, click.Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                AssertGlyphBand(hello, Assert.Single(highlight.Bands));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Committed_highlight_draws_behind_page_text()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("gypq", 72, 300, "Helvetica", 12);
                })
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(2, fragments.Count);
                var hello = fragments[0];
                var descenders = fragments[1];
                var surface = session.Page(1);
                var view = new SurfacePageView();
                view.Measure(new Size(820, 720));
                view.Arrange(new Rect(0, 0, 820, 720));
                view.Show(surface);
                view.SetFragments(fragments);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                var band = Assert.Single(highlight.Bands);
                AssertGlyphBand(hello, band);
                surface.ClearSelection();
                view.SetFragments(fragments);

                var bitmap = Render(view, 820, 720);
                var ink = GlyphInk(surface.Content, hello);
                var glyph = DarkPixel(bitmap, ink);
                Assert.True(glyph.R < 40 && glyph.G < 40 && glyph.B < 40, $"glyph pixel {glyph} is covered");
                var fill = BandPixel(bitmap, band, ink);
                Assert.True(fill.R > 180 && fill.G > 180 && fill.B < 180, $"band pixel {fill} is not the highlight fill");

                Draw(surface, new Point(descenders.Bounds.Left, Center(descenders.Bounds).Y), new Point(descenders.Bounds.Right, Center(descenders.Bounds).Y));
                var second = Assert.IsType<HighlightMarkup>(surface.Layer.Items[1]);
                AssertGlyphBand(descenders, Assert.Single(second.Bands));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Continuous_highlight_draws_behind_page_text_and_strike_through_stays_on_top()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var continuousSource = RepoFile("src/Libs/PdfViewer/Surface/ContinuousPageVisual.cs");
            var highlightAt = continuousSource.IndexOf("context.DrawDrawing(_surface.Highlights);", StringComparison.Ordinal);
            var textAt = continuousSource.IndexOf("PageText.Draw(context, _surface.Content, _fragments);", StringComparison.Ordinal);
            var marksAt = continuousSource.IndexOf("context.DrawDrawing(_surface.Marks);", StringComparison.Ordinal);
            Assert.True(highlightAt >= 0 && textAt > highlightAt && marksAt > textAt);

            var highlightDefaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            var strikeDefaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var surface = session.Page(1);
                var size = session.PageSize(1);
                var clip = ViewerTestHost.Await(session.EnsureClipAsync(1, new Rect(size), 96));
                var visual = new ContinuousPageVisual();
                visual.Show(1, size, 1, 0, 0);
                visual.ApplySurface(surface);
                visual.SetFragments(fragments);
                visual.ApplyClip(clip.Image, clip.Clip);
                var start = new Point(hello.Bounds.Left, hello.Bounds.Top);
                var end = new Point(hello.Bounds.Right, hello.Bounds.Bottom);
                var ink = GlyphInk(surface.Content, hello);

                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, highlightDefaults, fragments));
                Draw(surface, start, end);
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                var band = Assert.Single(highlight.Bands);
                surface.ClearSelection();
                visual.ApplySurface(surface);
                var width = Math.Max(1, (int)Math.Ceiling(size.Width));
                var height = Math.Max(1, (int)Math.Ceiling(size.Height));
                var committedHighlight = Render(visual, width, height);
                var committedGlyph = DarkPixel(committedHighlight, ink);
                Assert.True(committedGlyph.R < 40 && committedGlyph.G < 40 && committedGlyph.B < 40, $"continuous highlight covered glyph pixel {committedGlyph}");
                var highlightFill = BandPixel(committedHighlight, band, ink);
                Assert.True(highlightFill.R > 180 && highlightFill.G > 180 && highlightFill.B < 180, $"continuous highlight pixel {highlightFill} is not the highlight fill");
                surface.Layer.Clear();

                surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, strikeDefaults, fragments));
                Draw(surface, start, end);
                var strike = Assert.IsType<StrikeThroughMarkup>(Assert.Single(surface.Layer.Items));
                var strikeBand = Assert.Single(strike.Bands);
                surface.ClearSelection();
                visual.ApplySurface(surface);
                var committedStrike = Render(visual, width, height);
                var drawn = DrawnBand(strikeBand);
                var mid = new Rect(drawn.Left, drawn.Top + (drawn.Height / 2) - 1, drawn.Width, 2);
                var committedStroke = StrokePixel(committedStrike, mid);
                Assert.True(committedStroke.R > 180 && committedStroke.G < 80 && committedStroke.B < 80, $"continuous strike-through pixel {committedStroke} is not the strike-through color");
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Continuous_pane_keeps_previously_highlighted_text_readable()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var pageView = new SurfacePageView();
                var root = new Grid();
                root.Children.Add(pageView);
                root.Measure(new Size(400, 500));
                root.Arrange(new Rect(0, 0, 400, 500));
                pageView.Measure(new Size(400, 500));
                pageView.Arrange(new Rect(0, 0, 400, 500));
                var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
                var pane = new DocumentPane(root, pageView, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
                root.Measure(new Size(400, 500));
                root.Arrange(new Rect(0, 0, 400, 500));
                pane.Show(session, 1, record: false);
                ViewerTestHost.Await(pane.Ready);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left, hello.Bounds.Top), new Point(hello.Bounds.Right, hello.Bounds.Bottom));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                var band = Assert.Single(highlight.Bands);
                surface.ClearSelection();
                pane.ToggleMode();
                ViewerTestHost.Await(pane.Ready);
                var visual = ContinuousPaneView.Visual(pane, 1);
                Assert.NotNull(visual);
                Assert.Null(visual.ClipImage);
                Assert.NotNull(visual.Surface);
                Assert.True(visual.Surface.IsRendered);
                Assert.False(visual.Surface.IsBitmap);
                var zoom = pane.View.Zoom > 0 ? pane.View.Zoom : 1;
                var size = session.PageSize(1);
                var width = Math.Max(1, (int)Math.Ceiling(size.Width * zoom));
                var height = Math.Max(1, (int)Math.Ceiling(size.Height * zoom));
                var bitmap = Render(visual, width, height);
                var ink = Scale(GlyphInk(visual.Surface.Content, hello), zoom);
                var glyph = DarkPixel(bitmap, ink);
                Assert.True(glyph.R < 40 && glyph.G < 40 && glyph.B < 40, $"continuous pane highlight covered glyph pixel {glyph}");
                var fill = BandPixel(bitmap, Scale(band, zoom), ink);
                Assert.True(fill.R > 180 && fill.G > 180 && fill.B < 180, $"continuous pane highlight pixel {fill} is not the highlight fill");
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_preview_draws_under_page_text_and_strike_through_stays_on_top()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var pageViewSource = RepoFile("src/Libs/PdfViewer/Surface/SurfacePageView.cs");
            var attacherSource = RepoFile("src/Libs/PdfViewer/Surface/ToolAttacher.cs");
            var highlightAt = pageViewSource.IndexOf("_root.Children.Add(_highlight);", StringComparison.Ordinal);
            var previewAt = pageViewSource.IndexOf("_root.Children.Add(_bandPreview);", StringComparison.Ordinal);
            var textAt = pageViewSource.IndexOf("_root.Children.Add(_text);", StringComparison.Ordinal);
            var markupAt = pageViewSource.IndexOf("_root.Children.Add(_markup);", StringComparison.Ordinal);
            var overlayAt = pageViewSource.IndexOf("_root.Children.Add(_overlay);", StringComparison.Ordinal);
            Assert.True(highlightAt >= 0 && previewAt > highlightAt && textAt > previewAt && markupAt > textAt && overlayAt > markupAt);
            Assert.Contains("Draw(_highlight, _page.Highlights);", pageViewSource, StringComparison.Ordinal);
            Assert.Contains("Draw(_bandPreview, _page.BandPreview);", pageViewSource, StringComparison.Ordinal);
            Assert.Contains("Draw(_markup, _page.Marks);", pageViewSource, StringComparison.Ordinal);
            Assert.Contains("Draw(_overlay, _page.Overlay);", pageViewSource, StringComparison.Ordinal);
            Assert.Contains("new HighlightTool(layer, surface.BandPreview, defaults, fragments)", attacherSource, StringComparison.Ordinal);
            Assert.Contains("new StrikeThroughTool(layer, overlay, defaults, fragments)", attacherSource, StringComparison.Ordinal);
            Assert.Contains("new RectangleTool(layer, overlay, defaults)", attacherSource, StringComparison.Ordinal);
            Assert.DoesNotContain("new HighlightTool(layer, overlay, defaults, fragments)", attacherSource, StringComparison.Ordinal);
            Assert.DoesNotContain("new StrikeThroughTool(layer, surface.BandPreview, defaults, fragments)", attacherSource, StringComparison.Ordinal);

            var highlightDefaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            var strikeDefaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var surface = session.Page(1);
                var view = new SurfacePageView();
                view.Measure(new Size(820, 720));
                view.Arrange(new Rect(0, 0, 820, 720));
                view.Show(surface);
                view.SetFragments(fragments);
                var start = new Point(hello.Bounds.Left, hello.Bounds.Top);
                var end = new Point(hello.Bounds.Right, hello.Bounds.Bottom);
                var bands = HighlightBand.Lines(fragments, start, end);
                var band = Assert.Single(bands);
                var ink = GlyphInk(surface.Content, hello);
                var drawn = DrawnBand(band);
                var mid = new Rect(drawn.Left, drawn.Top + (drawn.Height / 2) - 1, drawn.Width, 2);

                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, highlightDefaults, fragments));
                surface.PointerDown(start);
                surface.PointerMove(end);
                AssertHighlightPreview(surface.BandPreview, bands, highlightDefaults.Color);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.Layer.Items);
                var highlightPreview = Render(view, 820, 720);
                var highlightGlyph = DarkPixel(highlightPreview, ink);
                Assert.True(highlightGlyph.R < 40 && highlightGlyph.G < 40 && highlightGlyph.B < 40, $"highlight preview covered glyph pixel {highlightGlyph}");
                var highlightFill = BandPixel(highlightPreview, band, ink);
                Assert.True(highlightFill.R > 180 && highlightFill.G > 180 && highlightFill.B < 180, $"highlight preview pixel {highlightFill} is not the highlight fill");
                surface.PointerUp(end);
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal<Rect>(bands, highlight.Bands);
                Assert.Empty(surface.BandPreview.Children);
                Assert.Empty(surface.Overlay.Children);
                Assert.NotEmpty(surface.Highlights.Children);
                surface.ClearSelection();
                view.SetFragments(fragments);
                var committedHighlight = Render(view, 820, 720);
                var committedGlyph = DarkPixel(committedHighlight, ink);
                Assert.True(committedGlyph.R < 40 && committedGlyph.G < 40 && committedGlyph.B < 40, $"committed highlight covered glyph pixel {committedGlyph}");
                surface.Layer.Clear();

                surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, strikeDefaults, fragments));
                surface.PointerDown(start);
                surface.PointerMove(end);
                AssertStrikePreview(surface.Overlay, bands, strikeDefaults.Color, strikeDefaults.Thickness);
                Assert.Empty(surface.BandPreview.Children);
                Assert.Empty(surface.Layer.Items);
                var strikePreview = Render(view, 820, 720);
                var strikePreviewStroke = StrokePixel(strikePreview, mid);
                Assert.True(strikePreviewStroke.R > 180 && strikePreviewStroke.G < 80 && strikePreviewStroke.B < 80, $"strike-through preview pixel {strikePreviewStroke} is not the strike-through color");
                surface.PointerUp(end);
                Assert.IsType<StrikeThroughMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Empty(surface.BandPreview.Children);
                Assert.Empty(surface.Overlay.Children);
                Assert.NotEmpty(surface.Marks.Children);
                surface.ClearSelection();
                view.SetFragments(fragments);
                var committedStrike = Render(view, 820, 720);
                var committedStroke = StrokePixel(committedStrike, mid);
                Assert.True(committedStroke.R > 180 && committedStroke.G < 80 && committedStroke.B < 80, $"committed strike-through pixel {committedStroke} is not the strike-through color");
                surface.Layer.Clear();

                surface.Attach(new RectangleTool(surface.Layer, surface.Overlay, rectangleDefaults));
                surface.PointerDown(new Point(40, 50));
                surface.PointerMove(new Point(90, 100));
                Assert.NotEmpty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                surface.PointerUp(new Point(140, 180));
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_drag_on_one_line_does_not_include_the_next_line()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("TightA", 72, 200, "Helvetica", 12);
                    page.AddText("TightB", 72, 188, "Helvetica", 12);
                })
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(2, fragments.Count);
                var first = fragments[0];
                var second = fragments[1];
                Assert.Equal("TightA", first.Text);
                Assert.Equal("TightB", second.Text);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var ink = GlyphInk(surface.Content, first);
                Assert.False(ink.IsEmpty);
                Assert.True(ink.Bottom > second.Bounds.Top, $"ink {ink} does not reach the next fragment {second.Bounds}");
                Draw(surface, new Point(first.Bounds.Left, Center(first.Bounds).Y), new Point(first.Bounds.Right, Center(first.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                var band = Assert.Single(highlight.Bands);
                AssertGlyphBand(first, band);
                Assert.False(highlight.HitTest(Center(GlyphInk(surface.Content, second))));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_each_line_uses_the_union_of_its_fragment_bounds()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Title", 72, 520, "Helvetica", 24);
                    page.AddText("Body", 72, 460, "Helvetica", 12);
                    page.AddText("More", 140, 460, "Helvetica", 10);
                    page.AddText("Note", 72, 400, "Helvetica", 8);
                })
                .Save(path);
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            Assert.Contains("HighlightBand.Lines", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("HighlightBand.Covers", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("PageDrawing", toolSource, StringComparison.Ordinal);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(4, fragments.Count);
                var title = fragments[0];
                var body = fragments[1];
                var more = fragments[2];
                var note = fragments[3];
                Assert.Equal("Title", title.Text);
                Assert.Equal("Body", body.Text);
                Assert.Equal("More", more.Text);
                Assert.Equal("Note", note.Text);
                Assert.Equal(24, title.FontSize);
                Assert.Equal(12, body.FontSize);
                Assert.Equal(10, more.FontSize);
                Assert.Equal(8, note.FontSize);
                Assert.Equal(body.LineBox, more.LineBox);
                Assert.NotEqual(title.LineBox, body.LineBox);
                Assert.NotEqual(body.LineBox, note.LineBox);

                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                Draw(surface, new Point(title.Bounds.Left, Center(title.Bounds).Y), new Point(more.Bounds.Right, Center(note.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal(3, highlight.Bands.Count);
                AssertGlyphBand(title, highlight.Bands[0]);
                AssertLineBand(highlight.Bands[1], body, more);
                AssertGlyphBand(note, highlight.Bands[2]);
                Assert.Equal(title.Bounds.Height, highlight.Bands[0].Height, 3);
                Assert.Equal(Math.Max(body.Bounds.Bottom, more.Bounds.Bottom) - Math.Min(body.Bounds.Top, more.Bounds.Top), highlight.Bands[1].Height, 3);
                Assert.Equal(note.Bounds.Height, highlight.Bands[2].Height, 3);
                Assert.NotEqual(highlight.Bands[0].Height, highlight.Bands[1].Height);
                Assert.NotEqual(highlight.Bands[1].Height, highlight.Bands[2].Height);
                Assert.NotEqual(highlight.Bands[0].Bottom, highlight.Bands[1].Bottom);
                Assert.NotEqual(highlight.Bands[1].Bottom, highlight.Bands[2].Bottom);
                Assert.NotEqual(highlight.Bands[0].Width, highlight.Bands[1].Width);
                Assert.NotEqual(highlight.Bands[1].Width, highlight.Bands[2].Width);
                Assert.True(highlight.Bands[1].Right > body.Bounds.Right);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_multiline_drag_keeps_edge_lines_from_overlapping()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Big", 72, 520, "Helvetica", 24);
                    page.AddText("Title", 160, 520, "Helvetica", 24);
                    page.AddText("aa", 72, 470, "Helvetica", 8);
                    page.AddText("bb", 100, 470, "Helvetica", 8);
                    page.AddText("cc", 72, 456, "Helvetica", 8);
                    page.AddText("dd", 100, 456, "Helvetica", 8);
                    page.AddText("ee", 72, 442, "Helvetica", 8);
                    page.AddText("ff", 100, 442, "Helvetica", 8);
                    page.AddText("Big", 72, 400, "Helvetica", 24);
                    page.AddText("End", 160, 400, "Helvetica", 24);
                })
                .Save(path);
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            Assert.Contains("HighlightBand.Lines", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("HighlightBand.Covers", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("PageDrawing", toolSource, StringComparison.Ordinal);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(10, fragments.Count);
                var titleLeft = fragments[0];
                var titleRight = fragments[1];
                var midLeft = fragments[2];
                var midRight = fragments[3];
                var nextLeft = fragments[4];
                var nextRight = fragments[5];
                var laterLeft = fragments[6];
                var laterRight = fragments[7];
                var endLeft = fragments[8];
                var endRight = fragments[9];
                Assert.Equal("Big", titleLeft.Text);
                Assert.Equal("Title", titleRight.Text);
                Assert.Equal("aa", midLeft.Text);
                Assert.Equal("bb", midRight.Text);
                Assert.Equal("cc", nextLeft.Text);
                Assert.Equal("dd", nextRight.Text);
                Assert.Equal("ee", laterLeft.Text);
                Assert.Equal("ff", laterRight.Text);
                Assert.Equal("Big", endLeft.Text);
                Assert.Equal("End", endRight.Text);
                Assert.True(titleLeft.LineBox.IsEmpty);
                Assert.True(titleRight.LineBox.IsEmpty);
                Assert.Equal(midLeft.LineBox, midRight.LineBox);
                Assert.Equal(nextLeft.LineBox, nextRight.LineBox);
                Assert.Equal(laterLeft.LineBox, laterRight.LineBox);
                Assert.True(endLeft.LineBox.IsEmpty);
                Assert.True(endRight.LineBox.IsEmpty);
                Assert.True(PageFragments.SameTextLine(titleLeft.Bounds, titleRight.Bounds));
                Assert.True(PageFragments.SameTextLine(endLeft.Bounds, endRight.Bounds));
                Assert.False(PageFragments.SameTextLine(titleLeft.Bounds, midLeft.Bounds));
                Assert.False(PageFragments.SameTextLine(laterLeft.Bounds, endLeft.Bounds));

                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var right = Math.Max(titleRight.Bounds.Right, endRight.Bounds.Right);
                Draw(surface, new Point(titleLeft.Bounds.Left, Center(titleLeft.Bounds).Y), new Point(right, Center(endLeft.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal(5, highlight.Bands.Count);
                AssertLineBand(highlight.Bands[0], titleLeft, titleRight);
                AssertLineBand(highlight.Bands[1], midLeft, midRight);
                AssertLineBand(highlight.Bands[2], nextLeft, nextRight);
                AssertLineBand(highlight.Bands[3], laterLeft, laterRight);
                AssertLineBand(highlight.Bands[4], endLeft, endRight);
                Assert.Equal(Math.Min(titleLeft.Bounds.Top, titleRight.Bounds.Top), highlight.Bands[0].Top, 3);
                Assert.Equal(Math.Min(midLeft.Bounds.Top, midRight.Bounds.Top), highlight.Bands[1].Top, 3);
                Assert.Equal(Math.Min(nextLeft.Bounds.Top, nextRight.Bounds.Top), highlight.Bands[2].Top, 3);
                Assert.Equal(Math.Min(laterLeft.Bounds.Top, laterRight.Bounds.Top), highlight.Bands[3].Top, 3);
                Assert.Equal(Math.Min(endLeft.Bounds.Top, endRight.Bounds.Top), highlight.Bands[4].Top, 3);
                Assert.Equal(Math.Max(titleLeft.Bounds.Bottom, titleRight.Bounds.Bottom), highlight.Bands[0].Bottom, 3);
                Assert.Equal(Math.Max(midLeft.Bounds.Bottom, midRight.Bounds.Bottom), highlight.Bands[1].Bottom, 3);
                Assert.Equal(Math.Max(nextLeft.Bounds.Bottom, nextRight.Bounds.Bottom), highlight.Bands[2].Bottom, 3);
                Assert.Equal(Math.Max(laterLeft.Bounds.Bottom, laterRight.Bounds.Bottom), highlight.Bands[3].Bottom, 3);
                Assert.Equal(Math.Max(endLeft.Bounds.Bottom, endRight.Bounds.Bottom), highlight.Bands[4].Bottom, 3);
                for (var band = 0; band < highlight.Bands.Count; band++)
                {
                    for (var other = band + 1; other < highlight.Bands.Count; other++)
                    {
                        var overlap = Rect.Intersect(highlight.Bands[band], highlight.Bands[other]);
                        Assert.True(overlap.IsEmpty || overlap.Width <= 0 || overlap.Height <= 0, $"bands {band} and {other} overlap at {overlap}");
                    }
                }

                foreach (var fragment in fragments)
                {
                    var hits = 0;
                    foreach (var band in highlight.Bands)
                    {
                        if (band.IntersectsWith(fragment.Bounds))
                        {
                            hits++;
                        }
                    }

                    Assert.Equal(1, hits);
                }

                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_drag_shows_live_line_bands_then_commits_them()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                    page.AddText("Next", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            var highlightToolSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightTool.cs");
            var bandSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightBand.cs");
            var showAt = toolSource.IndexOf("private void Show", StringComparison.Ordinal);
            Assert.True(showAt >= 0);
            Assert.Contains("HighlightBand.Lines", toolSource[..showAt], StringComparison.Ordinal);
            Assert.Contains("HighlightBand.Lines", toolSource[showAt..], StringComparison.Ordinal);
            Assert.Contains("Create(bands).Draw", toolSource[showAt..], StringComparison.Ordinal);
            Assert.DoesNotContain("DrawPreview", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("DrawPreview", highlightToolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("PageDrawing", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("BandOffset", bandSource, StringComparison.Ordinal);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(3, fragments.Count);
                var hello = fragments[0];
                var world = fragments[1];
                var next = fragments[2];
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var start = new Point(hello.Bounds.Left, Center(hello.Bounds).Y);
                var end = new Point(world.Bounds.Right, Center(next.Bounds).Y);
                var drag = new Rect(start, end);
                var bands = HighlightBand.Lines(fragments, start, end);
                Assert.Equal(2, bands.Count);
                surface.PointerDown(start);
                surface.PointerMove(end);
                AssertHighlightPreview(surface.BandPreview, bands, defaults.Color);
                Assert.Empty(surface.Overlay.Children);
                Assert.NotEqual(DrawnBand(drag), Assert.IsType<RectangleGeometry>(Assert.IsType<GeometryDrawing>(surface.BandPreview.Children[0]).Geometry).Rect);
                Assert.Empty(surface.Layer.Items);
                surface.PointerUp(end);
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal(2, highlight.Bands.Count);
                Assert.Equal<Rect>(bands, highlight.Bands);
                AssertLineBand(highlight.Bands[0], hello, world);
                AssertLineBand(highlight.Bands[1], next);
                Assert.NotEqual(drag, highlight.Bands[0]);
                Assert.NotEqual(drag, highlight.Bands[1]);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                AssertFilledBands(surface.Layer, highlight);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_multiline_drag_includes_fragments_outside_the_drag_x_span()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                    page.AddText("Next", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(3, fragments.Count);
                var hello = fragments[0];
                var world = fragments[1];
                var next = fragments[2];
                Assert.Equal(hello.LineBox, world.LineBox);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var start = new Point(hello.Bounds.Left, Center(hello.Bounds).Y);
                var end = new Point(hello.Bounds.Right, Center(next.Bounds).Y);
                var drag = new Rect(start, end);
                Assert.False(world.Bounds.IntersectsWith(drag));
                var bands = HighlightBand.Lines(fragments, start, end);
                Assert.Equal(2, bands.Count);
                surface.PointerDown(start);
                surface.PointerMove(end);
                AssertHighlightPreview(surface.BandPreview, bands, defaults.Color);
                Assert.Empty(surface.Overlay.Children);
                Assert.True(bands[0].Right > world.Bounds.Left);
                surface.PointerUp(end);
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal(2, highlight.Bands.Count);
                Assert.Equal<Rect>(bands, highlight.Bands);
                AssertLineBand(highlight.Bands[0], hello, world);
                AssertLineBand(highlight.Bands[1], next);
                Assert.True(highlight.Bands[0].Right > world.Bounds.Left);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                AssertFilledBands(surface.Layer, highlight);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_descender_lines_use_the_same_vertical_anchor()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("gypq", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(2, fragments.Count);
                var hello = fragments[0];
                var descenders = fragments[1];
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var helloInk = GlyphInk(surface.Content, hello);
                var descenderInk = GlyphInk(surface.Content, descenders);
                Assert.True(descenderInk.Bottom - descenders.Bounds.Bottom > helloInk.Bottom - hello.Bounds.Bottom + 1);
                Draw(surface, new Point(hello.Bounds.Left, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                Draw(surface, new Point(descenders.Bounds.Left, Center(descenders.Bounds).Y), new Point(descenders.Bounds.Right, Center(descenders.Bounds).Y));
                var first = Assert.IsType<HighlightMarkup>(surface.Layer.Items[0]);
                var second = Assert.IsType<HighlightMarkup>(surface.Layer.Items[1]);
                var helloBand = Assert.Single(first.Bands);
                var descenderBand = Assert.Single(second.Bands);
                AssertGlyphBand(hello, helloBand);
                AssertGlyphBand(descenders, descenderBand);
                Assert.Equal(helloBand.Bottom - hello.Bounds.Bottom, descenderBand.Bottom - descenders.Bounds.Bottom, 3);
                Assert.Equal(helloBand.Top - hello.Bounds.Top, descenderBand.Top - descenders.Bounds.Top, 3);
                Assert.True(descenderInk.Bottom > descenderBand.Bottom);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_preview_and_commit_complete_on_a_dense_page()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    for (var row = 0; row < 40; row++)
                    {
                        for (var column = 0; column < 8; column++)
                        {
                            page.AddText("Word", 72 + (column * 60), 720 - (row * 16), "Helvetica", 12);
                        }
                    }
                })
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(320, fragments.Count);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, defaults, fragments));
                var start = Center(fragments[0].Bounds);
                var end = Center(fragments[fragments.Count - 1].Bounds);
                var clock = Stopwatch.StartNew();
                surface.PointerDown(start);
                var mid = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
                surface.PointerMove(mid);
                var midBands = HighlightBand.Lines(fragments, start, mid);
                Assert.NotEmpty(midBands);
                AssertHighlightPreview(surface.BandPreview, midBands, defaults.Color);
                Assert.Empty(surface.Overlay.Children);
                surface.PointerMove(end);
                var bands = HighlightBand.Lines(fragments, start, end);
                Assert.Equal(40, bands.Count);
                AssertHighlightPreview(surface.BandPreview, bands, defaults.Color);
                Assert.Empty(surface.Overlay.Children);
                surface.PointerUp(end);
                clock.Stop();
                Assert.True(clock.ElapsedMilliseconds < 1000, $"highlight drag took {clock.ElapsedMilliseconds} ms");
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                Assert.Equal(40, highlight.Bands.Count);
                Assert.Equal<Rect>(bands, highlight.Bands);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                AssertFilledBands(surface.Layer, highlight);
                foreach (var band in highlight.Bands)
                {
                    Assert.True(band.Width > 0 && band.Height > 0);
                }
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Strike_through_drag_uses_highlight_bands_and_draws_on_the_marks_layer()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                    page.AddText("Next", 72, 400, "Helvetica", 12);
                })
                .Save(path);
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            var strikeToolSource = RepoFile("src/Libs/PdfViewer/Surface/StrikeThroughTool.cs");
            var strikeMarkupSource = RepoFile("src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs");
            var highlightMarkupSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightMarkup.cs");
            Assert.Contains("HighlightBand.Lines", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("HighlightBand.Lines", strikeToolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("DrawPreview", strikeToolSource, StringComparison.Ordinal);
            Assert.Contains("BandList", strikeMarkupSource, StringComparison.Ordinal);
            Assert.Contains("BandList", highlightMarkupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("Rect.Union", strikeMarkupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("class HighlightMarkup", strikeMarkupSource, StringComparison.Ordinal);

            var store = new UIPersistence(storePath);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            Assert.True(defaults.ShowsStroke);
            Assert.False(defaults.ShowsHighlight);
            Assert.Equal(Colors.Red, defaults.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, defaults.Thickness);
            Assert.Equal(Colors.Red.ToString(), Read(store, SurfaceDefaults.ColorKey(SurfaceToolKind.StrikeThrough)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackThickness), Read(store, SurfaceDefaults.ThicknessKey(SurfaceToolKind.StrikeThrough)));

            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                Assert.Equal(3, fragments.Count);
                var hello = fragments[0];
                var world = fragments[1];
                var next = fragments[2];
                var surface = session.Page(1);
                var layer = surface.Layer;
                surface.Attach(new StrikeThroughTool(layer, surface.Overlay, defaults, fragments));
                var start = new Point(hello.Bounds.Left, Center(hello.Bounds).Y);
                var end = new Point(world.Bounds.Right, Center(next.Bounds).Y);
                var drag = new Rect(start, end);
                var bands = HighlightBand.Lines(fragments, start, end);
                Assert.Equal(2, bands.Count);
                surface.PointerDown(start);
                surface.PointerMove(end);
                AssertStrikePreview(surface.Overlay, bands, defaults.Color, defaults.Thickness);
                Assert.Empty(surface.BandPreview.Children);
                Assert.Empty(layer.Items);
                surface.PointerUp(end);
                var strike = Assert.IsType<StrikeThroughMarkup>(Assert.Single(layer.Items));
                Assert.IsNotType<HighlightMarkup>(strike);
                Assert.Same(strike, surface.Selected);
                Assert.Equal(Colors.Red, strike.Color);
                Assert.Equal(SurfaceStroke.FallbackThickness, strike.Thickness);
                Assert.Equal(2, strike.Bands.Count);
                Assert.Equal<Rect>(bands, strike.Bands);
                AssertLineBand(strike.Bands[0], hello, world);
                AssertLineBand(strike.Bands[1], next);
                Assert.Empty(surface.Overlay.Children);
                Assert.Empty(surface.BandPreview.Children);
                Assert.Empty(layer.Highlights.Children);
                Assert.Equal(2, layer.Marks.Children.Count);
                AssertStrokeBands(layer, strike);
                Assert.True(strike.HitTest(Center(hello.Bounds)));
                Assert.True(strike.HitTest(Center(next.Bounds)));
                Assert.False(strike.HitsHandle(Center(hello.Bounds)));

                surface.Stop();
                surface.PointerDown(Center(strike.Bands[0]));
                Assert.Same(strike, surface.Selected);
                var adorners = Assert.IsType<GeometryDrawing>(Assert.Single(surface.Adorners.Children));
                Assert.Equal(strike.Bounds, Assert.IsType<RectangleGeometry>(adorners.Geometry).Rect);
                var shifted = Center(strike.Bands[0]) + new Vector(36, 24);
                surface.PointerMove(shifted);
                surface.PointerUp(shifted);
                AssertLineBand(strike.Bands[0], hello, world);
                Assert.Single(layer.Items);

                surface.UpdateStroke(strike, Colors.Blue, 5);
                Assert.Equal(Colors.Blue, strike.Color);
                Assert.Equal(5, strike.Thickness);
                Assert.Equal(Colors.Red, defaults.Color);
                AssertStrokeBands(layer, strike);

                surface.Layer.Clear();
                surface.Attach(new HighlightTool(layer, surface.BandPreview, LoadDefaults(storePath, SurfaceToolKind.Highlight), fragments));
                Draw(surface, Center(next.Bounds), new Point(next.Bounds.Right, Center(next.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(layer.Items));
                surface.ClearSelection();
                surface.Attach(new StrikeThroughTool(layer, surface.Overlay, defaults, fragments));
                Draw(surface, Center(hello.Bounds), Center(world.Bounds));
                strike = Assert.IsType<StrikeThroughMarkup>(layer.Items[1]);
                surface.UpdateStroke(strike, Colors.Blue, 5);
                Assert.Single(layer.Highlights.Children);
                Assert.Single(layer.Marks.Children);

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedHighlight = Assert.IsType<HighlightMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedStrike = Assert.IsType<StrikeThroughMarkup>(loaded.Page(1).Layer.Items[1]);
                Assert.Equal<Rect>(strike.Bands, loadedStrike.Bands);
                Assert.Equal(Colors.Blue, loadedStrike.Color);
                Assert.Equal(5, loadedStrike.Thickness);
                Assert.Equal<Rect>(highlight.Bands, loadedHighlight.Bands);
                Assert.Single(loaded.Page(1).Layer.Highlights.Children);
                Assert.Single(loaded.Page(1).Layer.Marks.Children);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Strike_through_stroke_covers_the_glyph_center()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var defaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var surface = session.Page(1);
                var view = new SurfacePageView();
                view.Measure(new Size(820, 720));
                view.Arrange(new Rect(0, 0, 820, 720));
                view.Show(surface);
                view.SetFragments(fragments);
                surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, defaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                var strike = Assert.IsType<StrikeThroughMarkup>(Assert.Single(surface.Layer.Items));
                var band = Assert.Single(strike.Bands);
                surface.ClearSelection();
                view.SetFragments(fragments);

                var bitmap = Render(view, 820, 720);
                var ink = GlyphInk(surface.Content, hello);
                var drawn = DrawnBand(band);
                var mid = new Rect(drawn.Left, drawn.Top + (drawn.Height / 2) - 1, drawn.Width, 2);
                var stroke = StrokePixel(bitmap, mid);
                Assert.True(stroke.R > 180 && stroke.G < 80 && stroke.B < 80, $"stroke pixel {stroke} is not the strike-through color");
                Assert.True(ink.Width > 0 && ink.Height > 0);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Highlight_and_strike_through_draw_at_the_hardcoded_band_offset()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = NewStorePath();
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            var bandSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightBand.cs");
            var toolSource = RepoFile("src/Libs/PdfViewer/Surface/BandTool.cs");
            var highlightMarkupSource = RepoFile("src/Libs/PdfViewer/Surface/HighlightMarkup.cs");
            var strikeMarkupSource = RepoFile("src/Libs/PdfViewer/Surface/StrikeThroughMarkup.cs");
            var offsetSource = RepoFile("src/Libs/PdfViewer/Surface/BandOffset.cs");
            Assert.DoesNotContain("BandOffset", bandSource, StringComparison.Ordinal);
            Assert.Contains("HighlightBand.Lines", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("BandOffset.Apply", toolSource, StringComparison.Ordinal);
            Assert.DoesNotContain("0.74", highlightMarkupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("0.74", strikeMarkupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("OffsetFraction", highlightMarkupSource, StringComparison.Ordinal);
            Assert.DoesNotContain("OffsetFraction", strikeMarkupSource, StringComparison.Ordinal);
            Assert.Contains("BandOffset.Apply", highlightMarkupSource, StringComparison.Ordinal);
            Assert.Contains("BandOffset.Apply", strikeMarkupSource, StringComparison.Ordinal);
            Assert.Contains("0.74", offsetSource, StringComparison.Ordinal);
            Assert.Contains("Rect.Offset", offsetSource, StringComparison.Ordinal);

            var highlightDefaults = LoadDefaults(storePath, SurfaceToolKind.Highlight);
            var strikeDefaults = LoadDefaults(storePath, SurfaceToolKind.StrikeThrough);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                var surface = session.Page(1);
                surface.Attach(new HighlightTool(surface.Layer, surface.BandPreview, highlightDefaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(surface.Layer.Items));
                var highlightBand = Assert.Single(highlight.Bands);
                Assert.Equal(hello.Bounds.Left, highlightBand.Left, 3);
                Assert.Equal(hello.Bounds.Right, highlightBand.Right, 3);
                Assert.Equal(hello.Bounds.Top, highlightBand.Top, 3);
                Assert.Equal(hello.Bounds.Bottom, highlightBand.Bottom, 3);
                AssertFilledBands(surface.Layer, highlight);
                var fill = Assert.IsType<RectangleGeometry>(Assert.IsType<GeometryDrawing>(Assert.Single(surface.Layer.Highlights.Children)).Geometry).Rect;
                Assert.Equal(DrawnBand(highlightBand), fill);
                Assert.Equal(highlightBand.Top + ((0.74 - 0.5) * highlightBand.Height), fill.Top, 3);

                surface.ClearSelection();
                surface.Attach(new StrikeThroughTool(surface.Layer, surface.Overlay, strikeDefaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left - 8, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                var strike = Assert.IsType<StrikeThroughMarkup>(surface.Layer.Items[1]);
                var strikeBand = Assert.Single(strike.Bands);
                Assert.Equal(hello.Bounds.Top, strikeBand.Top, 3);
                Assert.Equal(hello.Bounds.Bottom, strikeBand.Bottom, 3);
                AssertStrokeBands(surface.Layer, strike);
                var line = Assert.IsType<LineGeometry>(Assert.IsType<GeometryDrawing>(surface.Layer.Marks.Children[0]).Geometry);
                var drawn = DrawnBand(strikeBand);
                Assert.Equal(drawn.Top + (drawn.Height / 2), line.StartPoint.Y, 3);
                Assert.Equal(strikeBand.Top + (0.74 * strikeBand.Height), line.StartPoint.Y, 3);
                Assert.True(strike.HitTest(Center(hello.Bounds)));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    private static Point Center(Rect bounds)
    {
        return new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    }

    private static Rect DrawnBand(Rect band)
    {
        return BandOffset.Apply(band);
    }

    private static void AssertGlyphBand(PageFragment fragment, Rect band)
    {
        Assert.Equal(fragment.Bounds.Left, band.Left, 3);
        Assert.Equal(fragment.Bounds.Right, band.Right, 3);
        Assert.Equal(fragment.Bounds.Top, band.Top, 3);
        Assert.Equal(fragment.Bounds.Bottom, band.Bottom, 3);
    }

    private static void AssertLineBand(Rect band, params PageFragment[] fragments)
    {
        Assert.NotEmpty(fragments);
        var union = fragments[0].Bounds;
        foreach (var fragment in fragments)
        {
            union = Rect.Union(union, fragment.Bounds);
        }

        Assert.Equal(union.Left, band.Left, 3);
        Assert.Equal(union.Right, band.Right, 3);
        Assert.Equal(union.Top, band.Top, 3);
        Assert.Equal(union.Bottom, band.Bottom, 3);
    }

    private static Rect GlyphInk(Drawing content, PageFragment fragment)
    {
        var ink = Rect.Empty;
        CollectInk(content, Transform.Identity, fragment, ref ink);
        return ink;
    }

    private static void CollectInk(Drawing drawing, Transform transform, PageFragment fragment, ref Rect ink)
    {
        if (drawing is DrawingGroup group)
        {
            var next = transform;
            if (group.Transform is not null && !group.Transform.Value.IsIdentity)
            {
                var combined = new TransformGroup();
                combined.Children.Add(group.Transform);
                if (!transform.Value.IsIdentity)
                {
                    combined.Children.Add(transform);
                }

                next = combined;
            }

            foreach (var child in group.Children)
            {
                CollectInk(child, next, fragment, ref ink);
            }

            return;
        }

        if (drawing is not GeometryDrawing && drawing is not GlyphRunDrawing)
        {
            return;
        }

        var bounds = drawing.Bounds.IsEmpty ? Rect.Empty : transform.TransformBounds(drawing.Bounds);
        var area = fragment.Bounds;
        if (bounds.IsEmpty || bounds.Height <= 0 || bounds.Width <= 0 || area.IsEmpty)
        {
            return;
        }

        if (bounds.Height > area.Height * 2 || bounds.Right <= area.Left || bounds.Left >= area.Right)
        {
            return;
        }

        var center = bounds.Top + (bounds.Height / 2);
        if (center < area.Top || center > area.Bottom)
        {
            return;
        }

        ink = ink.IsEmpty ? bounds : Rect.Union(ink, bounds);
    }

    private static Rect Scale(Rect area, double zoom)
    {
        return new Rect(area.X * zoom, area.Y * zoom, area.Width * zoom, area.Height * zoom);
    }

    private static RenderTargetBitmap Render(FrameworkElement view, int width, int height)
    {
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var context = background.RenderOpen())
        {
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
        }

        bitmap.Render(background);
        bitmap.Render(view);
        return bitmap;
    }

    private static Color DarkPixel(RenderTargetBitmap bitmap, Rect ink)
    {
        var darkest = Colors.White;
        var darkestSum = int.MaxValue;
        ForPixels(bitmap, ink, color =>
        {
            var sum = color.R + color.G + color.B;
            if (sum < darkestSum)
            {
                darkestSum = sum;
                darkest = color;
            }
        });
        return darkest;
    }

    private static Color BandPixel(RenderTargetBitmap bitmap, Rect band, Rect ink)
    {
        Color? found = null;
        ForPixels(bitmap, band, color =>
        {
            if (found is not null)
            {
                return;
            }

            if (color.R > 180 && color.G > 180 && color.B < 180 && color.R + color.G + color.B > 400)
            {
                found = color;
            }
        });
        Assert.True(found is Color, $"no highlight fill in band {band} around ink {ink}");
        return found!.Value;
    }

    private static void ForPixels(RenderTargetBitmap bitmap, Rect area, Action<Color> visit)
    {
        var left = Math.Max(0, (int)Math.Floor(area.Left));
        var top = Math.Max(0, (int)Math.Floor(area.Top));
        var right = Math.Min(bitmap.PixelWidth - 1, (int)Math.Ceiling(area.Right));
        var bottom = Math.Min(bitmap.PixelHeight - 1, (int)Math.Ceiling(area.Bottom));
        var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                var index = ((y * bitmap.PixelWidth) + x) * 4;
                visit(Color.FromRgb(pixels[index + 2], pixels[index + 1], pixels[index]));
            }
        }
    }

    private static void AssertStrokeBands(MarkupLayer layer, StrikeThroughMarkup strike)
    {
        Assert.Equal(strike.Bands.Count, layer.Marks.Children.Count);
        for (var index = 0; index < strike.Bands.Count; index++)
        {
            var drawing = Assert.IsType<GeometryDrawing>(layer.Marks.Children[index]);
            var line = Assert.IsType<LineGeometry>(drawing.Geometry);
            var drawn = DrawnBand(strike.Bands[index]);
            var y = drawn.Top + (drawn.Height / 2);
            Assert.Equal(drawn.Left, line.StartPoint.X, 3);
            Assert.Equal(drawn.Right, line.EndPoint.X, 3);
            Assert.Equal(y, line.StartPoint.Y, 3);
            Assert.Equal(y, line.EndPoint.Y, 3);
            var pen = Assert.IsType<Pen>(drawing.Pen);
            Assert.Equal(strike.Thickness, pen.Thickness);
            var brush = Assert.IsType<SolidColorBrush>(pen.Brush);
            Assert.Equal(strike.Color, brush.Color);
            Assert.Null(drawing.Brush);
        }
    }

    private static Color StrokePixel(RenderTargetBitmap bitmap, Rect area)
    {
        Color? found = null;
        ForPixels(bitmap, area, color =>
        {
            if (found is not null)
            {
                return;
            }

            if (color.R > 180 && color.G < 80 && color.B < 80)
            {
                found = color;
            }
        });
        Assert.True(found is Color, $"no strike-through stroke in {area}");
        return found!.Value;
    }

    private static void AssertFilledBands(MarkupLayer layer, HighlightMarkup highlight)
    {
        Assert.Equal(highlight.Bands.Count, layer.Highlights.Children.Count);
        for (var index = 0; index < highlight.Bands.Count; index++)
        {
            var drawing = Assert.IsType<GeometryDrawing>(layer.Highlights.Children[index]);
            Assert.Equal(DrawnBand(highlight.Bands[index]), Assert.IsType<RectangleGeometry>(drawing.Geometry).Rect);
            var brush = Assert.IsType<SolidColorBrush>(drawing.Brush);
            Assert.Equal(highlight.Color, brush.Color);
            Assert.Equal(highlight.Opacity, brush.Opacity);
            Assert.Null(drawing.Pen);
        }
    }

    private static void AssertHighlightPreview(DrawingGroup overlay, IReadOnlyList<Rect> bands, Color color)
    {
        Assert.Equal(bands.Count, overlay.Children.Count);
        for (var index = 0; index < bands.Count; index++)
        {
            var drawing = Assert.IsType<GeometryDrawing>(overlay.Children[index]);
            Assert.Equal(DrawnBand(bands[index]), Assert.IsType<RectangleGeometry>(drawing.Geometry).Rect);
            var brush = Assert.IsType<SolidColorBrush>(drawing.Brush);
            Assert.Equal(color, brush.Color);
            Assert.Equal(SurfaceHighlightDefaults.FallbackOpacity, brush.Opacity);
            Assert.Null(drawing.Pen);
        }
    }

    private static void AssertStrikePreview(DrawingGroup overlay, IReadOnlyList<Rect> bands, Color color, double thickness)
    {
        Assert.Equal(bands.Count, overlay.Children.Count);
        for (var index = 0; index < bands.Count; index++)
        {
            var drawing = Assert.IsType<GeometryDrawing>(overlay.Children[index]);
            var line = Assert.IsType<LineGeometry>(drawing.Geometry);
            var drawn = DrawnBand(bands[index]);
            var y = drawn.Top + (drawn.Height / 2);
            Assert.Equal(drawn.Left, line.StartPoint.X, 3);
            Assert.Equal(drawn.Right, line.EndPoint.X, 3);
            Assert.Equal(y, line.StartPoint.Y, 3);
            Assert.Equal(y, line.EndPoint.Y, 3);
            var pen = Assert.IsType<Pen>(drawing.Pen);
            Assert.Equal(thickness, pen.Thickness);
            var brush = Assert.IsType<SolidColorBrush>(pen.Brush);
            Assert.Equal(color, brush.Color);
            Assert.Null(drawing.Brush);
        }
    }

    private static string RepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Missing " + relative);
    }

    private static void AssertNoCharacterBoxApi(string source)
    {
        Assert.DoesNotContain("FPDFTextGetCharBox", source, StringComparison.Ordinal);
        Assert.DoesNotContain("FPDFText_GetCharBox", source, StringComparison.Ordinal);
        Assert.DoesNotContain("FPDFTextGetLooseCharBox", source, StringComparison.Ordinal);
        Assert.DoesNotContain("fpdf_text", source, StringComparison.Ordinal);
        Assert.DoesNotContain("PDFiumCore", source, StringComparison.Ordinal);
    }

    private static byte[] PaddedPng()
    {
        const int size = 80;
        const int ink = 4;
        var pixels = new byte[size * size * 4];
        var origin = (size - ink) / 2;
        for (var y = origin; y < origin + ink; y++)
        {
            for (var x = origin; x < origin + ink; x++)
            {
                var pixel = ((y * size) + x) * 4;
                pixels[pixel + 2] = 255;
                pixels[pixel + 3] = 255;
            }
        }

        var bitmap = BitmapSource.Create(size, size, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static void AssertLoaded(DocumentSession session, string path)
    {
        using var renderer = new PdfPageRenderer();
        renderer.Load(path);
        Assert.Equal(path, session.Path);
        Assert.Equal(renderer.PageCount, session.PageCount);
        Assert.Equal(renderer.Bookmarks.Count, session.Bookmarks.Count);
        for (var index = 0; index < renderer.Bookmarks.Count; index++)
        {
            Assert.Equal(renderer.Bookmarks[index].Title, session.Bookmarks[index].Title);
            Assert.Equal(renderer.Bookmarks[index].Page, session.Bookmarks[index].Page);
            Assert.Equal(renderer.Bookmarks[index].Children.Count, session.Bookmarks[index].Children.Count);
        }

        Assert.True(session.PageCount > 0);
        Assert.Single(session.Pages);
        var first = session.Pages[1];
        Assert.Same(session.Page(1), first);
        Assert.True(first.IsRendered);
        Assert.NotEmpty(first.Content.Children);
        Assert.False(first.Content.Bounds.IsEmpty);
        Assert.Empty(first.Layer.Items);
        Assert.Empty(first.Highlights.Children);
        Assert.Empty(first.Marks.Children);
        Assert.Same(session.Markup.Highlights, first.Highlights);
        Assert.Same(session.Markup.Marks, first.Marks);
        Assert.Same(session.Markup, first.Layer);
        Assert.Empty(first.Overlay.Children);
        Assert.Empty(first.Adorners.Children);
        Assert.Null(first.Selected);
        Assert.Equal(Transform.Identity, first.Transform);
        for (var number = 2; number <= renderer.PageCount; number++)
        {
            Assert.False(session.Pages.ContainsKey(number));
        }

        Assert.Empty(session.Markup.Items);
    }

    private static LineGeometry DrawnLine(MarkupLayer layer, int index)
    {
        var drawing = Assert.IsType<GeometryDrawing>(layer.Marks.Children[index]);
        return Assert.IsType<LineGeometry>(drawing.Geometry);
    }

    private static Rect DrawnRect(MarkupLayer layer, int index)
    {
        var drawing = Assert.IsType<GeometryDrawing>(layer.Marks.Children[index]);
        var geometry = Assert.IsType<RectangleGeometry>(drawing.Geometry);
        return geometry.Rect;
    }

    [Fact]
    public void Tool_defaults_persist_the_locked_property_set()
    {
        var rectanglePath = NewStorePath();
        var linePath = NewStorePath();
        var arrowPath = NewStorePath();
        var cloudPath = NewStorePath();
        var highlightPath = NewStorePath();
        var strikePath = NewStorePath();
        var textBoxPath = NewStorePath();
        var typewriterPath = NewStorePath();
        var calloutPath = NewStorePath();
        var stampPath = NewStorePath();
        try
        {
            var rectangle = LoadDefaults(rectanglePath, SurfaceToolKind.Rectangle);
            var rectangleStore = new UIPersistence(rectanglePath);
            Assert.Equal(SurfaceStroke.FallbackFill, rectangle.Stroke.Fill);
            Assert.Equal(SurfaceStroke.FallbackFillOpacity, rectangle.Stroke.FillOpacity);
            Assert.Equal(SurfaceStroke.FallbackFill.ToString(), Read(rectangleStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackFillOpacity), Read(rectangleStore, SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(string.Empty, Read(rectangleStore, SurfaceDefaults.ScallopKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(string.Empty, Read(rectangleStore, SurfaceDefaults.ArrowSizeKey(SurfaceToolKind.Rectangle)));
            Assert.Equal(string.Empty, Read(rectangleStore, SurfaceDefaults.InvertKey(SurfaceToolKind.Rectangle)));
            SetColor(rectangle, Colors.Blue);
            var rectangleReloaded = LoadDefaults(rectanglePath, SurfaceToolKind.Rectangle);
            Assert.Equal(Colors.Blue, rectangleReloaded.Color);
            Assert.Equal(SurfaceStroke.FallbackFill, rectangleReloaded.Stroke.Fill);
            Assert.Equal(SurfaceStroke.FallbackFillOpacity, rectangleReloaded.Stroke.FillOpacity);

            var line = LoadDefaults(linePath, SurfaceToolKind.Line);
            var lineStore = new UIPersistence(linePath);
            Assert.Equal(SurfaceStroke.FallbackColor, line.Color);
            Assert.Equal(SurfaceStroke.FallbackThickness, line.Thickness);
            Assert.Equal(string.Empty, Read(lineStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.Line)));
            Assert.Equal(string.Empty, Read(lineStore, SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Line)));
            Assert.Equal(string.Empty, Read(lineStore, SurfaceDefaults.ScallopKey(SurfaceToolKind.Line)));
            Assert.Equal(string.Empty, Read(lineStore, SurfaceDefaults.ArrowSizeKey(SurfaceToolKind.Line)));
            Assert.Equal(string.Empty, Read(lineStore, SurfaceDefaults.InvertKey(SurfaceToolKind.Line)));

            var arrowStore = new UIPersistence(arrowPath);
            LoadDefaults(arrowPath, SurfaceToolKind.Arrow);
            Assert.Equal(string.Empty, Read(arrowStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.Arrow)));
            Assert.Equal(string.Empty, Read(arrowStore, SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Arrow)));
            Assert.Equal(string.Empty, Read(arrowStore, SurfaceDefaults.ScallopKey(SurfaceToolKind.Arrow)));
            Assert.Equal(string.Empty, Read(arrowStore, SurfaceDefaults.InvertKey(SurfaceToolKind.Arrow)));
            var arrow = LoadDefaults(arrowPath, SurfaceToolKind.Arrow);
            Assert.Equal(SurfaceStroke.FallbackArrowSize, arrow.Stroke.ArrowSize);
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackArrowSize), Read(arrowStore, SurfaceDefaults.ArrowSizeKey(SurfaceToolKind.Arrow)));

            var cloud = LoadDefaults(cloudPath, SurfaceToolKind.Cloud);
            var cloudStore = new UIPersistence(cloudPath);
            Assert.Equal(SurfaceStroke.FallbackFill, cloud.Stroke.Fill);
            Assert.Equal(SurfaceStroke.FallbackFillOpacity, cloud.Stroke.FillOpacity);
            Assert.Equal(SurfaceStroke.FallbackScallop, cloud.Stroke.Scallop);
            Assert.Equal(SurfaceStroke.FallbackInvert, cloud.Stroke.Invert);
            Assert.Equal(SurfaceStroke.FallbackFill.ToString(), Read(cloudStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.Cloud)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackFillOpacity), Read(cloudStore, SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Cloud)));
            Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackScallop), Read(cloudStore, SurfaceDefaults.ScallopKey(SurfaceToolKind.Cloud)));
            Assert.Equal(SurfaceStroke.FallbackInvert.ToString(), Read(cloudStore, SurfaceDefaults.InvertKey(SurfaceToolKind.Cloud)));
            Assert.Equal(string.Empty, Read(cloudStore, SurfaceDefaults.ArrowSizeKey(SurfaceToolKind.Cloud)));

            var highlight = LoadDefaults(highlightPath, SurfaceToolKind.Highlight);
            var highlightStore = new UIPersistence(highlightPath);
            Assert.Equal(Colors.Yellow, highlight.Color);
            Assert.Equal(SurfaceHighlightDefaults.FallbackOpacity, highlight.HighlightOpacity);
            Assert.Equal(SurfaceHighlightDefaults.MaximumPercent * SurfaceHighlightDefaults.FallbackOpacity, SurfaceHighlightDefaults.Percent(highlight.HighlightOpacity));
            Assert.Equal(SurfaceHighlightDefaults.FallbackOpacity, SurfaceHighlightDefaults.FromPercent(SurfaceHighlightDefaults.Percent(highlight.HighlightOpacity)));
            Assert.True(SurfaceHighlightDefaults.IsPercent(SurfaceHighlightDefaults.Percent(highlight.HighlightOpacity)));
            Assert.False(SurfaceHighlightDefaults.IsPercent(SurfaceHighlightDefaults.MaximumPercent + 1));
            Assert.Equal(Colors.Yellow.ToString(), Read(highlightStore, SurfaceHighlightDefaults.ColorKey));
            Assert.Equal(InvariantNumber.Text(SurfaceHighlightDefaults.FallbackOpacity), Read(highlightStore, SurfaceHighlightDefaults.OpacityKey));
            Assert.Equal(string.Empty, Read(highlightStore, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Highlight)));
            SetColor(highlight, Colors.Orange);
            var highlightReloaded = LoadDefaults(highlightPath, SurfaceToolKind.Highlight);
            Assert.Equal(Colors.Orange, highlightReloaded.Color);
            Assert.Equal(SurfaceHighlightDefaults.FallbackOpacity, highlightReloaded.HighlightOpacity);

            var strikeStore = new UIPersistence(strikePath);
            LoadDefaults(strikePath, SurfaceToolKind.StrikeThrough);
            Assert.Equal(string.Empty, Read(strikeStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.StrikeThrough)));
            Assert.Equal(string.Empty, Read(strikeStore, SurfaceDefaults.FillOpacityKey(SurfaceToolKind.StrikeThrough)));
            Assert.Equal(string.Empty, Read(strikeStore, SurfaceDefaults.ScallopKey(SurfaceToolKind.StrikeThrough)));

            var textBox = LoadDefaults(textBoxPath, SurfaceToolKind.TextBox);
            var textBoxStore = new UIPersistence(textBoxPath);
            Assert.False(textBox.Text.Bold);
            Assert.False(textBox.Text.Italic);
            Assert.False(textBox.Text.Underline);
            Assert.Equal(SurfaceText.FallbackHorizontalAlignment, textBox.Text.HorizontalAlignment);
            Assert.Equal(SurfaceText.FallbackVerticalAlignment, textBox.Text.VerticalAlignment);
            Assert.Equal(SurfaceText.FallbackFill, textBox.Text.Fill);
            Assert.Equal(SurfaceText.FallbackFillOpacity, textBox.Text.FillOpacity);
            Assert.Equal(SurfaceText.FallbackBold.ToString(), Read(textBoxStore, SurfaceTextDefaults.BoldKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackItalic.ToString(), Read(textBoxStore, SurfaceTextDefaults.ItalicKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackUnderline.ToString(), Read(textBoxStore, SurfaceTextDefaults.UnderlineKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackHorizontalAlignment.ToString(), Read(textBoxStore, SurfaceTextDefaults.HorizontalAlignmentKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackVerticalAlignment.ToString(), Read(textBoxStore, SurfaceTextDefaults.VerticalAlignmentKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackFill.ToString(), Read(textBoxStore, SurfaceTextDefaults.FillColorKey));
            Assert.Equal(InvariantNumber.Text(SurfaceText.FallbackFillOpacity), Read(textBoxStore, SurfaceTextDefaults.FillOpacityKey));
            Assert.Equal(InvariantNumber.Text(SurfaceText.FallbackThickness), Read(textBoxStore, SurfaceTextDefaults.ThicknessKey));
            SetFontSize(textBox, 18);
            var textBoxReloaded = LoadDefaults(textBoxPath, SurfaceToolKind.TextBox);
            Assert.Equal(18, textBoxReloaded.FontSize);
            Assert.False(textBoxReloaded.Text.Bold);
            Assert.Equal(SurfaceText.FallbackFill, textBoxReloaded.Text.Fill);

            var typewriter = LoadDefaults(typewriterPath, SurfaceToolKind.Typewriter);
            var typewriterStore = new UIPersistence(typewriterPath);
            Assert.False(typewriter.Text.Bold);
            Assert.Equal(SurfaceText.FallbackHorizontalAlignment, typewriter.Text.HorizontalAlignment);
            Assert.Equal(SurfaceText.FallbackBold.ToString(), Read(typewriterStore, SurfaceTextDefaults.BoldKey(SurfaceToolKind.Typewriter)));
            Assert.Equal(string.Empty, Read(typewriterStore, SurfaceTextDefaults.FillColorKey));
            Assert.Equal(string.Empty, Read(typewriterStore, SurfaceTextDefaults.FillOpacityKey));
            Assert.Equal(string.Empty, Read(typewriterStore, SurfaceTextDefaults.BoldKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(typewriterStore, SurfaceDefaults.ColorKey(SurfaceToolKind.Typewriter)));

            var callout = LoadDefaults(calloutPath, SurfaceToolKind.Callout);
            var calloutStore = new UIPersistence(calloutPath);
            Assert.False(callout.Text.Bold);
            Assert.Equal(SurfaceText.FallbackVerticalAlignment, callout.Text.VerticalAlignment);
            Assert.Equal(Colors.Transparent, callout.Callout.Fill);
            Assert.Equal(0, callout.Callout.FillOpacity);
            Assert.Equal(SurfaceText.FallbackBold.ToString(), Read(calloutStore, SurfaceTextDefaults.BoldKey(SurfaceToolKind.Callout)));
            Assert.Equal(Colors.Transparent.ToString(), Read(calloutStore, SurfaceCalloutDefaults.FillColorKey));
            Assert.Equal(InvariantNumber.Text(0), Read(calloutStore, SurfaceCalloutDefaults.FillOpacityKey));
            Assert.Equal(InvariantNumber.Text(SurfaceCallout.FallbackThickness), Read(calloutStore, SurfaceCalloutDefaults.ThicknessKey));
            Assert.Equal(string.Empty, Read(calloutStore, SurfaceTextDefaults.BoldKey(SurfaceToolKind.TextBox)));
            Assert.Equal(SurfaceText.FallbackColor.ToString(), Read(calloutStore, SurfaceDefaults.ColorKey(SurfaceToolKind.Callout)));

            var stamp = LoadDefaults(stampPath, SurfaceToolKind.Stamp);
            var stampStore = new UIPersistence(stampPath);
            Assert.False(stamp.ShowsStroke);
            Assert.False(stamp.ShowsText);
            Assert.False(stamp.ShowsCallout);
            Assert.False(stamp.ShowsHighlight);
            Assert.Equal(string.Empty, Read(stampStore, SurfaceDefaults.ColorKey(SurfaceToolKind.Stamp)));
            Assert.Equal(string.Empty, Read(stampStore, SurfaceDefaults.ThicknessKey(SurfaceToolKind.Stamp)));
            Assert.Equal(string.Empty, Read(stampStore, SurfaceDefaults.FillColorKey(SurfaceToolKind.Stamp)));
        }
        finally
        {
            DeleteStore(rectanglePath);
            DeleteStore(linePath);
            DeleteStore(arrowPath);
            DeleteStore(cloudPath);
            DeleteStore(highlightPath);
            DeleteStore(strikePath);
            DeleteStore(textBoxPath);
            DeleteStore(typewriterPath);
            DeleteStore(calloutPath);
            DeleteStore(stampPath);
        }
    }

    [Fact]
    public void Draw_paths_consume_the_persisted_markup_properties()
    {
        var path = CreatePdf();
        var rectanglePath = NewStorePath();
        var arrowPath = NewStorePath();
        var cloudPath = NewStorePath();
        var textBoxPath = NewStorePath();
        var typewriterPath = NewStorePath();
        var calloutPath = NewStorePath();
        var highlightPath = NewStorePath();
        try
        {
            LoadDefaults(rectanglePath, SurfaceToolKind.Rectangle);
            var rectangleStore = new UIPersistence(rectanglePath);
            ViewerTestHost.Await(rectangleStore.SaveAsync(SurfaceDefaults.FillColorKey(SurfaceToolKind.Rectangle), Colors.Yellow.ToString()));
            ViewerTestHost.Await(rectangleStore.SaveAsync(SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Rectangle), InvariantNumber.Text(40)));
            var rectangleDefaults = LoadDefaults(rectanglePath, SurfaceToolKind.Rectangle);

            LoadDefaults(cloudPath, SurfaceToolKind.Cloud);
            var cloudStore = new UIPersistence(cloudPath);
            ViewerTestHost.Await(cloudStore.SaveAsync(SurfaceDefaults.FillColorKey(SurfaceToolKind.Cloud), Colors.Lime.ToString()));
            ViewerTestHost.Await(cloudStore.SaveAsync(SurfaceDefaults.FillOpacityKey(SurfaceToolKind.Cloud), InvariantNumber.Text(50)));
            ViewerTestHost.Await(cloudStore.SaveAsync(SurfaceDefaults.ScallopKey(SurfaceToolKind.Cloud), InvariantNumber.Text(24)));
            ViewerTestHost.Await(cloudStore.SaveAsync(SurfaceDefaults.InvertKey(SurfaceToolKind.Cloud), true.ToString()));
            var cloudDefaults = LoadDefaults(cloudPath, SurfaceToolKind.Cloud);

            LoadDefaults(arrowPath, SurfaceToolKind.Arrow);
            var arrowStore = new UIPersistence(arrowPath);
            ViewerTestHost.Await(arrowStore.SaveAsync(SurfaceDefaults.ArrowSizeKey(SurfaceToolKind.Arrow), InvariantNumber.Text(16)));
            var arrowDefaults = LoadDefaults(arrowPath, SurfaceToolKind.Arrow);

            LoadDefaults(textBoxPath, SurfaceToolKind.TextBox);
            var textBoxStore = new UIPersistence(textBoxPath);
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.ThicknessKey, InvariantNumber.Text(5)));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.FillColorKey, Colors.Aqua.ToString()));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.FillOpacityKey, InvariantNumber.Text(30)));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.BoldKey(SurfaceToolKind.TextBox), true.ToString()));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.ItalicKey(SurfaceToolKind.TextBox), true.ToString()));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.UnderlineKey(SurfaceToolKind.TextBox), true.ToString()));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.HorizontalAlignmentKey(SurfaceToolKind.TextBox), HorizontalAlignment.Center.ToString()));
            ViewerTestHost.Await(textBoxStore.SaveAsync(SurfaceTextDefaults.VerticalAlignmentKey(SurfaceToolKind.TextBox), VerticalAlignment.Bottom.ToString()));
            var textBoxDefaults = LoadDefaults(textBoxPath, SurfaceToolKind.TextBox);

            LoadDefaults(typewriterPath, SurfaceToolKind.Typewriter);
            var typewriterStore = new UIPersistence(typewriterPath);
            ViewerTestHost.Await(typewriterStore.SaveAsync(SurfaceTextDefaults.BoldKey(SurfaceToolKind.Typewriter), true.ToString()));
            ViewerTestHost.Await(typewriterStore.SaveAsync(SurfaceTextDefaults.ItalicKey(SurfaceToolKind.Typewriter), true.ToString()));
            ViewerTestHost.Await(typewriterStore.SaveAsync(SurfaceTextDefaults.UnderlineKey(SurfaceToolKind.Typewriter), true.ToString()));
            ViewerTestHost.Await(typewriterStore.SaveAsync(SurfaceTextDefaults.HorizontalAlignmentKey(SurfaceToolKind.Typewriter), HorizontalAlignment.Right.ToString()));
            var typewriterDefaults = LoadDefaults(typewriterPath, SurfaceToolKind.Typewriter);

            LoadDefaults(calloutPath, SurfaceToolKind.Callout);
            var calloutStore = new UIPersistence(calloutPath);
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceCalloutDefaults.ThicknessKey, InvariantNumber.Text(7)));
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceTextDefaults.BoldKey(SurfaceToolKind.Callout), true.ToString()));
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceTextDefaults.ItalicKey(SurfaceToolKind.Callout), true.ToString()));
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceTextDefaults.UnderlineKey(SurfaceToolKind.Callout), true.ToString()));
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceTextDefaults.HorizontalAlignmentKey(SurfaceToolKind.Callout), HorizontalAlignment.Center.ToString()));
            ViewerTestHost.Await(calloutStore.SaveAsync(SurfaceTextDefaults.VerticalAlignmentKey(SurfaceToolKind.Callout), VerticalAlignment.Center.ToString()));
            var calloutDefaults = LoadDefaults(calloutPath, SurfaceToolKind.Callout);

            LoadDefaults(highlightPath, SurfaceToolKind.Highlight);
            var highlightStore = new UIPersistence(highlightPath);
            ViewerTestHost.Await(highlightStore.SaveAsync(SurfaceHighlightDefaults.OpacityKey, InvariantNumber.Text(0.8)));
            var highlightDefaults = LoadDefaults(highlightPath, SurfaceToolKind.Highlight);

            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var layer = surface.Layer;

                surface.Attach(new RectangleTool(layer, surface.Overlay, rectangleDefaults));
                Draw(surface, new Point(20, 20), new Point(120, 90));
                var rectangle = Assert.IsType<RectangleMarkup>(layer.Items[0]);
                Assert.Equal(Colors.Yellow, rectangle.Fill);
                Assert.Equal(40, rectangle.FillOpacity);
                AssertFill(layer.Marks, 0, Colors.Yellow, 40);
                AssertStroke(layer, 0, SurfaceStroke.FallbackColor, SurfaceStroke.FallbackThickness);

                surface.Attach(new CloudTool(layer, surface.Overlay, cloudDefaults));
                PlaceCloud(surface, new Point(160, 20), new Point(260, 20), new Point(210, 100));
                var cloud = Assert.IsType<CloudMarkup>(layer.Items[1]);
                Assert.Equal(Colors.Lime, cloud.Fill);
                Assert.Equal(50, cloud.FillOpacity);
                Assert.Equal(24, cloud.Scallop);
                Assert.True(cloud.Invert);
                Assert.True(HasFill(layer.Marks, Colors.Lime, 50));

                surface.Attach(new ArrowTool(layer, surface.Overlay, arrowDefaults));
                Draw(surface, new Point(320, 160), new Point(400, 220));
                var arrow = Assert.IsType<ArrowMarkup>(layer.Items[2]);
                Assert.Equal(16, arrow.ArrowSize);

                surface.Attach(new TextBoxTool(layer, surface.Overlay, textBoxDefaults));
                Draw(surface, new Point(20, 140), new Point(180, 220));
                surface.CommitEdit("Hello");
                var textBox = Assert.IsType<TextBoxMarkup>(layer.Items[3]);
                Assert.Equal(5, textBox.Thickness);
                Assert.Equal(Colors.Aqua, textBox.Fill);
                Assert.Equal(30, textBox.FillOpacity);
                Assert.True(textBox.Bold);
                Assert.True(textBox.Italic);
                Assert.True(textBox.Underline);
                Assert.Equal(HorizontalAlignment.Center, textBox.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Bottom, textBox.VerticalAlignment);
                Assert.True(HasFill(layer.Marks, Colors.Aqua, 30));
                Assert.Equal(5, DrawnPen(layer, textBox).Thickness);

                surface.Attach(new TypewriterTool(layer, surface.Overlay, typewriterDefaults));
                surface.PointerDown(new Point(220, 180));
                surface.CommitEdit("Typed");
                var typewriter = Assert.IsType<TypewriterMarkup>(layer.Items[4]);
                Assert.True(typewriter.Content.Bold);
                Assert.True(typewriter.Content.Italic);
                Assert.True(typewriter.Content.Underline);
                Assert.Equal(HorizontalAlignment.Right, typewriter.Content.HorizontalAlignment);

                surface.Attach(new CalloutTool(layer, surface.Overlay, calloutDefaults));
                PlaceCallout(surface, new Point(40, 280), new Point(160, 250));
                surface.CommitEdit("Note");
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[5]);
                Assert.Equal(7, callout.Thickness);
                Assert.True(callout.Content.Bold);
                Assert.True(callout.Content.Italic);
                Assert.True(callout.Content.Underline);
                Assert.Equal(HorizontalAlignment.Center, callout.Content.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Center, callout.Content.VerticalAlignment);
                Assert.Equal(7, DrawnThickness(layer.Marks, callout.BorderColor, 7));

                var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                var hello = Assert.Single(fragments);
                surface.Attach(new HighlightTool(layer, surface.BandPreview, highlightDefaults, fragments));
                Draw(surface, new Point(hello.Bounds.Left, Center(hello.Bounds).Y), new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                var highlight = Assert.IsType<HighlightMarkup>(layer.Items[6]);
                Assert.Equal(0.8, highlight.Opacity);
                AssertFilledBands(layer, highlight);

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedRectangle = Assert.IsType<RectangleMarkup>(loaded.Page(1).Layer.Items[0]);
                var loadedCloud = Assert.IsType<CloudMarkup>(loaded.Page(1).Layer.Items[1]);
                var loadedArrow = Assert.IsType<ArrowMarkup>(loaded.Page(1).Layer.Items[2]);
                var loadedText = Assert.IsType<TextBoxMarkup>(loaded.Page(1).Layer.Items[3]);
                var loadedTypewriter = Assert.IsType<TypewriterMarkup>(loaded.Page(1).Layer.Items[4]);
                var loadedCallout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(1).Layer.Items[5]);
                var loadedHighlight = Assert.IsType<HighlightMarkup>(loaded.Page(1).Layer.Items[6]);
                Assert.Equal(Colors.Yellow, loadedRectangle.Fill);
                Assert.Equal(40, loadedRectangle.FillOpacity);
                Assert.Equal(Colors.Lime, loadedCloud.Fill);
                Assert.Equal(50, loadedCloud.FillOpacity);
                Assert.Equal(24, loadedCloud.Scallop);
                Assert.True(loadedCloud.Invert);
                Assert.Equal(16, loadedArrow.ArrowSize);
                Assert.Equal(5, loadedText.Thickness);
                Assert.True(loadedText.Bold);
                Assert.Equal(HorizontalAlignment.Center, loadedText.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Bottom, loadedText.VerticalAlignment);
                Assert.True(loadedTypewriter.Content.Bold);
                Assert.Equal(HorizontalAlignment.Right, loadedTypewriter.Content.HorizontalAlignment);
                Assert.Equal(7, loadedCallout.Thickness);
                Assert.True(loadedCallout.Content.Italic);
                Assert.Equal(VerticalAlignment.Center, loadedCallout.Content.VerticalAlignment);
                Assert.Equal(0.8, loadedHighlight.Opacity);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(rectanglePath);
            DeleteStore(arrowPath);
            DeleteStore(cloudPath);
            DeleteStore(textBoxPath);
            DeleteStore(typewriterPath);
            DeleteStore(calloutPath);
            DeleteStore(highlightPath);
        }
    }

    [Fact]
    public void Alignment_reads_use_one_owner_and_the_text_box_editor_shows_fill()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var store = new UIPersistence(storePath);
            ViewerTestHost.Await(store.SaveAsync(SurfaceTextDefaults.HorizontalAlignmentKey(SurfaceToolKind.TextBox), "Nope"));
            ViewerTestHost.Await(store.SaveAsync(SurfaceTextDefaults.VerticalAlignmentKey(SurfaceToolKind.TextBox), "Nope"));
            var defaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            Assert.Equal(SurfaceText.FallbackHorizontalAlignment, defaults.Text.HorizontalAlignment);
            Assert.Equal(SurfaceText.FallbackVerticalAlignment, defaults.Text.VerticalAlignment);
            ViewerTestHost.Await(store.SaveAsync(SurfaceTextDefaults.FillColorKey, Colors.Aqua.ToString()));
            ViewerTestHost.Await(store.SaveAsync(SurfaceTextDefaults.FillOpacityKey, InvariantNumber.Text(40)));
            var textDefaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Pages[1];
                var layer = session.Markup;
                surface.Attach(new TextBoxTool(layer, surface.Overlay, textDefaults));
                Draw(surface, new Point(40, 50), new Point(240, 160));
                var box = Assert.IsType<TextBoxMarkup>(Assert.Single(layer.Items));
                Assert.True(surface.IsEditing);
                Assert.Equal(Colors.Aqua, box.Fill);
                Assert.Equal(40, box.FillOpacity);
                Assert.True(HasFill(layer.Marks, Colors.Aqua, 40));
                Assert.False(ContainsGlyph(layer.Marks));
                surface.CommitEdit("Hello");
                Assert.True(ContainsGlyph(layer.Marks));
                Assert.True(HasFill(layer.Marks, Colors.Aqua, 40));
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Fill_paints_each_filled_control_and_border_color_leaves_text_alone()
    {
        var path = CreatePdf();
        var storePath = NewStorePath();
        try
        {
            var rectangleDefaults = LoadDefaults(storePath, SurfaceToolKind.Rectangle);
            var cloudDefaults = LoadDefaults(storePath, SurfaceToolKind.Cloud);
            var textDefaults = LoadDefaults(storePath, SurfaceToolKind.TextBox);
            var calloutDefaults = LoadDefaults(storePath, SurfaceToolKind.Callout);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var surface = session.Page(1);
                var layer = surface.Layer;
                var commit = new SurfacePropertyCommit();

                surface.Attach(new RectangleTool(layer, surface.Overlay, rectangleDefaults));
                Draw(surface, new Point(20, 20), new Point(140, 100));
                var rectangle = Assert.IsType<RectangleMarkup>(Assert.Single(layer.Items));
                Assert.Same(rectangle, surface.Selected);
                var stroke = rectangle.Color;
                ViewerTestHost.Await(commit.FillAsync(surface, rectangleDefaults, Colors.Yellow, 100));
                Assert.Equal(Colors.Yellow, rectangle.Fill);
                Assert.Equal(100, rectangle.FillOpacity);
                Assert.Equal(stroke, rectangle.Color);
                AssertFill(layer.Marks, 0, Colors.Yellow, 100);

                surface.Attach(new CloudTool(layer, surface.Overlay, cloudDefaults));
                PlaceCloud(surface, new Point(180, 20), new Point(280, 30), new Point(220, 120));
                var cloud = Assert.IsType<CloudMarkup>(layer.Items[1]);
                Assert.Same(cloud, surface.Selected);
                ViewerTestHost.Await(commit.FillAsync(surface, cloudDefaults, Colors.Lime, 50));
                Assert.Equal(Colors.Lime, cloud.Fill);
                Assert.Equal(50, cloud.FillOpacity);
                Assert.Equal(SurfaceStroke.FallbackColor, cloud.Color);
                Assert.True(HasFill(layer.Marks, Colors.Lime, 50));

                surface.Attach(new TextBoxTool(layer, surface.Overlay, textDefaults));
                Draw(surface, new Point(20, 160), new Point(180, 240));
                var box = Assert.IsType<TextBoxMarkup>(layer.Items[2]);
                Assert.Same(box, surface.Selected);
                var textColor = box.Color;
                ViewerTestHost.Await(commit.TextBorderAsync(surface, textDefaults, Colors.Blue));
                Assert.Equal(textColor, box.Color);
                Assert.Equal(Colors.Blue, box.Border);
                Assert.Equal(Colors.Blue, Assert.IsType<SolidColorBrush>(DrawnPen(layer, box).Brush).Color);
                ViewerTestHost.Await(commit.FillAsync(surface, textDefaults, Colors.Aqua, 30));
                Assert.Equal(Colors.Aqua, box.Fill);
                Assert.Equal(30, box.FillOpacity);
                Assert.Equal(textColor, box.Color);
                Assert.Equal(Colors.Blue, box.Border);
                Assert.True(HasFill(layer.Marks, Colors.Aqua, 30));
                ViewerTestHost.Await(commit.TextAsync(surface, textDefaults, box.FontSize, Colors.Green));
                Assert.Equal(Colors.Green, box.Color);
                Assert.Equal(Colors.Blue, box.Border);
                Assert.Equal(Colors.Aqua, box.Fill);

                surface.Attach(new CalloutTool(layer, surface.Overlay, calloutDefaults));
                PlaceCallout(surface, new Point(40, 400), new Point(200, 280));
                var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(layer.Items[3]);
                Assert.Same(callout, surface.Selected);
                var calloutText = callout.Color;
                ViewerTestHost.Await(commit.CalloutAsync(surface, calloutDefaults, callout.Appearance.WithBorder(Colors.Orange)));
                Assert.Equal(calloutText, callout.Color);
                Assert.Equal(Colors.Orange, callout.BorderColor);
                ViewerTestHost.Await(commit.CalloutAsync(surface, calloutDefaults, callout.Appearance.WithFill(Colors.Pink, 60)));
                Assert.Equal(calloutText, callout.Color);
                Assert.Equal(Colors.Orange, callout.BorderColor);
                Assert.Equal(Colors.Pink, callout.FillColor);
                Assert.Equal(60, callout.FillOpacity);
                Assert.True(HasFill(layer.Marks, Colors.Pink, 60));

                ViewerTestHost.Await(session.SaveAsync());
                using var loaded = new DocumentSession();
                ViewerTestHost.Open(loaded, path);
                var loadedBox = Assert.IsType<TextBoxMarkup>(loaded.Page(1).Layer.Items[2]);
                var loadedCallout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(loaded.Page(1).Layer.Items[3]);
                Assert.Equal(Colors.Green, loadedBox.Color);
                Assert.Equal(Colors.Blue, loadedBox.Border);
                Assert.Equal(Colors.Aqua, loadedBox.Fill);
                Assert.Equal(30, loadedBox.FillOpacity);
                Assert.Equal(calloutText, loadedCallout.Color);
                Assert.Equal(Colors.Orange, loadedCallout.BorderColor);
                Assert.Equal(Colors.Pink, loadedCallout.FillColor);
                Assert.Equal(60, loadedCallout.FillOpacity);
            });
        }
        finally
        {
            DeleteFile(path);
            DeleteStore(storePath);
        }
    }

    private static DocumentPane Pane()
    {
        var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
        return new DocumentPane(new Grid(), new SurfacePageView(), new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
    }

    private static string CreatePdf()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        PdfDocumentBuilder.Create()
            .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
            .Save(path);
        return path;
    }

    private static string NewStorePath()
    {
        return Path.Combine(Path.GetTempPath(), "csi-surface-" + Guid.NewGuid().ToString("N"), "ui.json");
    }

    private static SurfaceToolDefaults LoadDefaults(string path, SurfaceToolKind kind)
    {
        return SurfaceToolDefaults.OpenAsync(new UIPersistence(path), kind).GetAwaiter().GetResult();
    }

    private static string Read(UIPersistence store, string key)
    {
        return store.LoadAsync(key).GetAwaiter().GetResult();
    }

    private static void SetColor(SurfaceToolDefaults defaults, Color color)
    {
        defaults.SetColorAsync(color).GetAwaiter().GetResult();
    }

    private static void SetFontSize(SurfaceToolDefaults defaults, double fontSize)
    {
        defaults.SetFontSizeAsync(fontSize).GetAwaiter().GetResult();
    }

    private static FormattedText BareText(string text, double fontSize)
    {
        return new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily(SurfaceText.FallbackFamily), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            fontSize,
            Brushes.Black,
            1);
    }

    private static bool ContainsGlyph(Drawing drawing)
    {
        switch (drawing)
        {
            case GlyphRunDrawing:
                return true;
            case DrawingGroup group:
                foreach (var child in group.Children)
                {
                    if (ContainsGlyph(child))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }

    private static string Lines(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
    }

    private static void SetThickness(SurfaceToolDefaults defaults, double thickness)
    {
        defaults.SetThicknessAsync(thickness).GetAwaiter().GetResult();
    }

    private static void AssertTextFits(TextContent content, Rect box, Point origin)
    {
        Assert.Equal(origin.X, box.X, 3);
        Assert.Equal(origin.Y, box.Y, 3);
        Assert.True(box.Right > 1000);
        var natural = BareText(content.Text, content.FontSize);
        var pad = TextContent.Padding;
        var innerWidth = box.Width - (pad * 2);
        var innerHeight = box.Height - (pad * 2);
        Assert.True(innerWidth >= natural.WidthIncludingTrailingWhitespace, $"inner {innerWidth} < text {natural.WidthIncludingTrailingWhitespace}");
        Assert.True(innerHeight >= natural.Height, $"inner {innerHeight} < text {natural.Height}");
        Assert.Equal(natural.WidthIncludingTrailingWhitespace + (pad * 2), box.Width, 3);
        Assert.Equal(natural.Height + (pad * 2), box.Height, 3);
        var shown = new FormattedText(
            content.Text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily(content.FontFamily), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            content.FontSize,
            Brushes.Black,
            1)
        {
            MaxTextWidth = innerWidth
        };
        Assert.True(shown.Height <= innerHeight);
        Assert.True(shown.WidthIncludingTrailingWhitespace <= innerWidth + 0.5);
        Assert.Equal(natural.Height, shown.Height, 1);
    }

    private static void PlaceCallout(PageSurface surface, Point tip, Point origin)
    {
        surface.PointerDown(tip);
        surface.PointerUp(tip);
        surface.PointerDown(origin);
        surface.PointerUp(origin);
    }

    private static Geometry CloudGeometry(bool invert)
    {
        var stroke = new SurfaceStroke(
            Colors.Red,
            SurfaceStroke.FallbackThickness,
            SurfaceStroke.FallbackFill,
            SurfaceStroke.FallbackFillOpacity,
            SurfaceStroke.FallbackScallop,
            SurfaceStroke.FallbackArrowSize,
            invert);
        var cloud = new CloudMarkup(
            new[]
            {
                new Point(20, 20),
                new Point(120, 20),
                new Point(120, 120),
                new Point(20, 120)
            },
            stroke);
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            cloud.Draw(context);
        }

        return Assert.IsType<GeometryDrawing>(Assert.Single(group.Children)).Geometry;
    }

    private static void PlaceCloud(PageSurface surface, Point first, Point second, Point third)
    {
        surface.PointerDown(first);
        surface.PointerUp(first);
        surface.PointerDown(second);
        surface.PointerUp(second);
        surface.PointerDown(third);
        surface.PointerUp(third);
        surface.PointerDown(first);
        surface.PointerUp(first);
    }

    private static bool HasFill(Drawing drawing, Color color, double opacity)
    {
        switch (drawing)
        {
            case GeometryDrawing geometry when geometry.Brush is SolidColorBrush brush:
                return brush.Color == color && Math.Abs(brush.Opacity - (opacity / SurfaceCallout.MaximumOpacity)) < 0.001;
            case DrawingGroup group:
                foreach (var child in group.Children)
                {
                    if (HasFill(child, color, opacity))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }

    private static void Draw(PageSurface surface, Point start, Point end)
    {
        surface.PointerDown(start);
        surface.PointerMove(new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2));
        surface.PointerUp(end);
    }

    private static void AssertStroke(MarkupLayer layer, int index, Color color, double thickness)
    {
        var drawing = Assert.IsType<GeometryDrawing>(layer.Marks.Children[index]);
        Assert.NotNull(drawing.Pen);
        var brush = Assert.IsType<SolidColorBrush>(drawing.Pen.Brush);
        Assert.Equal(color, brush.Color);
        Assert.Equal(thickness, drawing.Pen.Thickness);
    }

    private static void AssertFill(DrawingGroup marks, int index, Color color, double opacity)
    {
        var drawing = Assert.IsType<GeometryDrawing>(marks.Children[index]);
        var brush = Assert.IsType<SolidColorBrush>(drawing.Brush);
        Assert.Equal(color, brush.Color);
        Assert.Equal(opacity / SurfaceCallout.MaximumOpacity, brush.Opacity);
        var penBrush = Assert.IsType<SolidColorBrush>(Assert.IsType<Pen>(drawing.Pen).Brush);
        Assert.Equal(1, penBrush.Opacity);
    }

    private static Pen DrawnPen(MarkupLayer layer, TextBoxMarkup textBox)
    {
        foreach (var child in layer.Marks.Children)
        {
            if (child is GeometryDrawing drawing
                && drawing.Geometry is RectangleGeometry geometry
                && geometry.Rect == textBox.Bounds
                && drawing.Pen is Pen pen)
            {
                return pen;
            }
        }

        Assert.Fail("The text box border was not drawn.");
        return null!;
    }

    private static double DrawnThickness(Drawing drawing, Color color, double expected)
    {
        Assert.True(HasDrawnThickness(drawing, color, expected), "The callout border was not drawn.");
        return expected;
    }

    private static bool HasDrawnThickness(Drawing drawing, Color color, double expected)
    {
        switch (drawing)
        {
            case GeometryDrawing geometry when geometry.Pen?.Brush is SolidColorBrush brush
                && brush.Color == color
                && geometry.Pen.Thickness == expected:
                return true;
            case DrawingGroup group:
                foreach (var child in group.Children)
                {
                    if (HasDrawnThickness(child, color, expected))
                    {
                        return true;
                    }
                }

                break;
        }

        return false;
    }

    private static void AssertWhite(RenderTargetBitmap bitmap, double x, double y)
    {
        var pixel = Pixel(bitmap, x, y);
        Assert.Equal(255, pixel.A);
        Assert.Equal(255, pixel.R);
        Assert.Equal(255, pixel.G);
        Assert.Equal(255, pixel.B);
    }

    private static void AssertTransparent(RenderTargetBitmap bitmap, double x, double y)
    {
        Assert.Equal(0, Pixel(bitmap, x, y).A);
    }

    private static Color Pixel(RenderTargetBitmap bitmap, double x, double y)
    {
        var px = Math.Clamp((int)Math.Floor(x), 0, bitmap.PixelWidth - 1);
        var py = Math.Clamp((int)Math.Floor(y), 0, bitmap.PixelHeight - 1);
        var pixels = new byte[4];
        bitmap.CopyPixels(new Int32Rect(px, py, 1, 1), pixels, 4, 0);
        return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
    }

    private static void DeleteFile(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void DeleteStore(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
