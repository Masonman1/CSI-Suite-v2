using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupHighlightTests
{
    [Fact]
    public void Drag_normalizes_a_highlight_and_the_body_accepts_hits()
    {
        var session = new MarkupSession();
        var page = new Size(100, 100);
        session.Press(new Point(60, 70), page);
        session.Move(new Point(20, 30), page);
        var markup = Assert.IsType<PdfMarkup>(session.Release(MarkupKind.Highlight, 1, Colors.Red, 2, 40));
        Assert.Equal(MarkupKind.Highlight, markup.Kind);
        Assert.Equal(new Point(20, 30), markup.Start);
        Assert.Equal(new Point(60, 70), markup.End);
        Assert.Equal(Colors.Red, markup.Color);
        Assert.Equal(40, markup.Opacity);
        Assert.True(MarkupSession.Hits(markup, new Point(40, 50)));
        Assert.False(MarkupSession.Hits(markup, new Point(10, 10)));
        Assert.True(MarkupSession.Hits(markup, new Rect(50, 60, 20, 20)));
        Assert.False(MarkupSession.Hits(markup, new Rect(70, 80, 10, 10)));
        Assert.True(MarkupSession.TryHitHandle(markup, markup.End, 8, out var handle));
        Assert.Equal(MarkupHandle.SouthEast, handle);

        var moved = markup.With(new Vector(4, 5));
        Assert.Equal(new Point(24, 35), moved.Start);
        Assert.Equal(new Point(64, 75), moved.End);
        var resized = moved.With(MarkupHandle.SouthEast, new Vector(6, -4), page);
        Assert.Equal(new Point(24, 35), resized.Start);
        Assert.Equal(new Point(70, 71), resized.End);
        Assert.Equal(moved.Color, resized.Color);
        Assert.Equal(moved.Opacity, resized.Opacity);
    }

    [Fact]
    public void Snap_uses_glyphs_under_the_pointer_and_leaves_empty_space_free()
    {
        var glyphs = new[]
        {
            new Rect(10, 10, 8, 12),
            new Rect(18, 10, 8, 12),
            new Rect(26, 10, 8, 12),
        };
        Assert.False(HighlightSnap.TryBounds(glyphs, new Point(0, 40), new Point(20, 70), out _));
        Assert.False(HighlightSnap.TryBounds(glyphs, new Point(0, 16), new Point(40, 16), out _));

        Assert.True(HighlightSnap.TryBounds(glyphs, new Point(14, 16), new Point(14, 16), out var one));
        Assert.Equal(new Rect(10, 13, 8, 12), one);
        Assert.Equal(glyphs[0].Left, one.Left);
        Assert.Equal(glyphs[0].Right, one.Right);

        Assert.True(HighlightSnap.TryBounds(glyphs, new Point(14, 16), new Point(30, 16), out var line));
        Assert.Equal(new Rect(10, 13, 24, 12), line);
        Assert.True(line.Left < 14);
        Assert.True(line.Right > 30);
    }

    [Fact]
    public void Snap_joins_each_text_line_into_one_band()
    {
        var glyphs = new[]
        {
            new Rect(10, 10, 6, 12),
            new Rect(20, 14, 6, 8),
            new Rect(30, 10, 6, 12),
            new Rect(12, 40, 8, 10),
        };
        Assert.True(HighlightSnap.TryFit(glyphs, new Point(13, 16), new Point(33, 16), out var line, out var lineBounds));
        var band = Assert.Single(line);
        Assert.Equal(new Rect(10, 13, 26, 12), band);
        Assert.Equal(band, lineBounds);
        Assert.True(band.Contains(new Point(18, 16)));
        Assert.False(glyphs[0].Contains(new Point(18, 16)));
        Assert.False(glyphs[1].Contains(new Point(18, 16)));

        Assert.True(HighlightSnap.TryFit(glyphs, new Point(13, 16), new Point(33, 45), out var both, out _));
        Assert.Equal(2, both.Count);
        Assert.Equal(new Rect(10, 13, 26, 12), both[0]);
        Assert.Equal(new Rect(12, 42.5, 8, 10), both[1]);
    }

    [Fact]
    public void Drag_over_a_line_matches_that_line_box_and_skips_the_next_line()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(144, 144), page =>
                {
                    page.AddText("Hello", 12, 100, "Helvetica", 12);
                    page.AddText("World", 70, 100, "Helvetica", 12);
                    page.AddText("Next", 12, 60, "Helvetica", 12);
                })
                .Save(path);
            IReadOnlyList<PageFragment> fragments;
            using (var vector = new VectorPage())
            {
                vector.Open(path);
                fragments = vector.Fragments(1);
            }

            Assert.Equal(3, fragments.Count);
            var line = fragments[0].LineBox;
            Assert.Equal(line, fragments[1].LineBox);
            var next = fragments[2].LineBox;
            Assert.NotEqual(line, next);
            var hello = fragments[0].Bounds;
            var world = fragments[1].Bounds;
            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                control.BeginHighlight();
                control.MarkupColor = Colors.Red;
                control.MarkupOpacity = 40;
                ViewerTestHost.Drag(Window.GetWindow(control)!, control.PageImage, Center(hello), Center(world));

                var text = Assert.Single(control.MarkupsOn(1));
                Assert.False(text.FreeLine);
                var band = Assert.Single(text.Glyphs);
                Assert.Equal(line.Left, band.Left);
                Assert.Equal(line.Right, band.Right);
                Assert.Equal(line.Height, band.Height);
                Assert.Equal(line.Top + (line.Height / 4), band.Top);
                Assert.False(band.IntersectsWith(next));
                var gap = new Point((hello.Right + world.Left) / 2, line.Top + (line.Height / 2));
                Assert.True(band.Contains(gap));
                Assert.False(hello.Contains(gap));
                Assert.False(world.Contains(gap));
                Assert.False(next.Contains(gap));
                AssertTranslucent(control, gap);
                var elsewhere = Center(next);
                Assert.False(band.Contains(elsewhere));
                var clear = ViewerTestHost.Pixel(
                    control.HighlightLayer,
                    (int)Math.Round(elsewhere.X),
                    (int)Math.Round(elsewhere.Y));
                Assert.True(clear.A < 20, $"highlight covered the next line {clear}");
            }, null, 640, 640);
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
    public void Drag_over_one_word_covers_only_that_word()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(360, 144), page =>
                {
                    page.AddText("Alpha", 36, 100, "Helvetica", 12);
                    page.AddText("Beta", 120, 100, "Helvetica", 12);
                    page.AddText("Gamma", 210, 100, "Helvetica", 12);
                })
                .Save(path);
            IReadOnlyList<PageFragment> fragments;
            using (var vector = new VectorPage())
            {
                vector.Open(path);
                fragments = vector.Fragments(1);
            }

            Assert.Equal(3, fragments.Count);
            var alpha = fragments[0].Bounds;
            var beta = fragments[1].Bounds;
            var gamma = fragments[2].Bounds;
            Assert.Equal("Beta", fragments[1].Text);
            Assert.True(beta.Left > alpha.Right);
            Assert.True(gamma.Left > beta.Right);
            Assert.Equal(fragments[0].LineBox, fragments[2].LineBox);
            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                control.BeginHighlight();
                control.MarkupColor = Colors.Red;
                control.MarkupOpacity = 40;
                var from = new Point(beta.Left + 1, Center(beta).Y);
                var to = new Point(beta.Right - 1, Center(beta).Y);
                ViewerTestHost.Drag(Window.GetWindow(control)!, control.PageImage, from, to);

                var text = Assert.Single(control.MarkupsOn(1));
                Assert.False(text.FreeLine);
                var band = Assert.Single(text.Glyphs);
                Assert.Equal(beta.Left, band.Left);
                Assert.Equal(beta.Right, band.Right);
                Assert.Equal(beta.Height, band.Height);
                Assert.Equal(beta.Top + (beta.Height / 4), band.Top);
                Assert.True(band.Right < gamma.Left);
                Assert.False(band.IntersectsWith(alpha));
                Assert.False(band.IntersectsWith(gamma));
                Assert.False(band.Contains(Center(alpha)));
                Assert.False(band.Contains(Center(gamma)));
                AssertTranslucent(control, Center(band));
                var clear = ViewerTestHost.Pixel(
                    control.HighlightLayer,
                    (int)Math.Round(Center(alpha).X),
                    (int)Math.Round(Center(alpha).Y));
                Assert.True(clear.A < 20, $"highlight covered Alpha {clear}");
            }, null, 640, 640);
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
    public void Drag_over_several_words_covers_only_those_words()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(360, 144), page =>
                {
                    page.AddText("Alpha", 36, 100, "Helvetica", 12);
                    page.AddText("Beta", 120, 100, "Helvetica", 12);
                    page.AddText("Gamma", 210, 100, "Helvetica", 12);
                })
                .Save(path);
            IReadOnlyList<PageFragment> fragments;
            using (var vector = new VectorPage())
            {
                vector.Open(path);
                fragments = vector.Fragments(1);
            }

            Assert.Equal(3, fragments.Count);
            var alpha = fragments[0].Bounds;
            var beta = fragments[1].Bounds;
            var gamma = fragments[2].Bounds;
            Assert.Equal(fragments[0].LineBox, fragments[2].LineBox);
            var span = Rect.Union(alpha, beta);
            Assert.True(span.Right < gamma.Left);
            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                control.BeginHighlight();
                control.MarkupColor = Colors.Red;
                control.MarkupOpacity = 40;
                ViewerTestHost.Drag(Window.GetWindow(control)!, control.PageImage, Center(alpha), Center(beta));

                var text = Assert.Single(control.MarkupsOn(1));
                Assert.False(text.FreeLine);
                var band = Assert.Single(text.Glyphs);
                Assert.Equal(span.Left, band.Left);
                Assert.Equal(span.Right, band.Right);
                Assert.Equal(span.Height, band.Height);
                Assert.Equal(span.Top + (span.Height / 4), band.Top);
                Assert.True(band.Right < gamma.Left);
                Assert.False(band.IntersectsWith(gamma));
                Assert.False(band.Contains(Center(gamma)));
                var gap = new Point((alpha.Right + beta.Left) / 2, band.Top + (band.Height / 2));
                Assert.True(band.Contains(gap));
                Assert.False(alpha.Contains(gap));
                Assert.False(beta.Contains(gap));
                AssertTranslucent(control, gap);
                var clear = ViewerTestHost.Pixel(
                    control.HighlightLayer,
                    (int)Math.Round(Center(gamma).X),
                    (int)Math.Round(Center(gamma).Y));
                Assert.True(clear.A < 20, $"highlight covered Gamma {clear}");
            }, null, 640, 640);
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
    public void Drag_over_one_line_of_a_title_block_stays_on_that_line()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(360, 240), page =>
                {
                    page.AddText("H", 16, 150, "Helvetica", 56);
                    page.AddText("North", 120, 188, "Helvetica", 12);
                    page.AddText("Middle", 120, 172, "Helvetica", 12);
                    page.AddText("South", 120, 156, "Helvetica", 12);
                    page.AddText("East", 260, 188, "Helvetica", 12);
                    page.AddText("Center", 260, 172, "Helvetica", 12);
                    page.AddText("West", 260, 156, "Helvetica", 12);
                })
                .Save(path);
            IReadOnlyList<PageFragment> fragments;
            using (var vector = new VectorPage())
            {
                vector.Open(path);
                fragments = vector.Fragments(1);
            }

            var block = Fragment(fragments, "H");
            var middle = Fragment(fragments, "Middle");
            var south = Fragment(fragments, "South");
            var center = Fragment(fragments, "Center");
            Assert.True(block.Bounds.Height > middle.Bounds.Height * 2, $"block {block.Bounds} is not taller than {middle.Bounds}");
            Assert.False(middle.Bounds.IntersectsWith(block.Bounds));
            Assert.False(middle.LineBox.IsEmpty);
            Assert.True(middle.LineBox.Height <= middle.Bounds.Height);
            Assert.False(middle.LineBox.IntersectsWith(south.Bounds));
            Assert.False(middle.LineBox.IntersectsWith(center.Bounds));
            Assert.False(middle.LineBox.IntersectsWith(block.Bounds));
            Assert.True(block.LineBox.IsEmpty);
            var lines = LineBoxes(fragments);
            Assert.False(HighlightSnap.TryBounds(lines, Center(block.Bounds), Center(block.Bounds), out _));

            var chars = Glyphs(path);
            var onLine = new List<Rect>();
            foreach (var glyph in chars)
            {
                if (middle.Bounds.Contains(Center(glyph)))
                {
                    onLine.Add(glyph);
                }
            }

            Assert.NotEmpty(onLine);
            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                var ink = Find(control, onLine.ToArray(), mark: true);
                var inkBefore = Sample(control, ink);
                control.BeginHighlight();
                control.MarkupColor = Colors.Red;
                control.MarkupOpacity = 40;
                var from = new Point(middle.Bounds.Left + 1, Center(middle.Bounds).Y);
                var to = new Point(middle.Bounds.Right - 1, Center(middle.Bounds).Y);
                ViewerTestHost.Drag(Window.GetWindow(control)!, control.PageImage, from, to);

                var text = Assert.Single(control.MarkupsOn(1));
                Assert.False(text.FreeLine);
                var band = Assert.Single(text.Glyphs);
                Assert.Equal(middle.Bounds.Left, band.Left);
                Assert.Equal(middle.Bounds.Right, band.Right);
                Assert.Equal(middle.Bounds.Height, band.Height);
                Assert.Equal(middle.Bounds.Top + (middle.Bounds.Height / 4), band.Top);
                Assert.True(band.Height <= middle.Bounds.Height);
                Assert.False(band.IntersectsWith(south.Bounds));
                Assert.False(band.IntersectsWith(center.Bounds));
                Assert.False(band.IntersectsWith(block.Bounds));
                Assert.False(band.Contains(Center(block.Bounds)));
                Assert.False(band.Contains(Center(center.Bounds)));
                Assert.False(band.Contains(Center(south.Bounds)));
                AssertTranslucent(control, Center(middle.Bounds));
                AssertSame(Sample(control, ink), inkBefore);
            }, null, 640, 640);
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
    public void Text_highlight_draws_one_continuous_band_behind_the_line()
    {
        WithHello((control, window, glyphs, line) =>
        {
            control.Zoom = 2;
            control.UpdateLayout();
            var ink = Find(control, glyphs, mark: true);
            var inkBefore = Sample(control, ink);
            control.BeginHighlight();
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = 40;
            ViewerTestHost.Drag(window, control.PageImage, Center(glyphs[0]), Center(glyphs[^1]));

            var text = Assert.Single(control.MarkupsOn(1));
            Assert.False(text.FreeLine);
            var band = Assert.Single(text.Glyphs);
            Assert.Equal(line.Left, band.Left);
            Assert.Equal(line.Right, band.Right);
            Assert.Equal(line.Height, band.Height);
            Assert.Equal(line.Top + (line.Height / 4), band.Top);
            var gap = Gap(glyphs, band);
            Assert.True(band.Contains(gap), $"band {band} missed {gap}");
            Assert.False(ContainsGlyph(glyphs, gap), $"gap {gap} is inside a glyph");
            AssertTranslucent(control, gap);
            AssertSame(Sample(control, ink), inkBefore);
        });
    }

    [Fact]
    public void Free_line_drag_keeps_the_marker_until_the_stroke_ends()
    {
        WithHello((control, window, glyphs, _) =>
        {
            control.BeginHighlight();
            var start = new Point(8, 70);
            var near = new Point(glyphs[0].Left - 2, Center(glyphs[0]).Y);
            Assert.True(HighlightSnap.Near(glyphs, near));
            Assert.False(HighlightSnap.TryBounds(glyphs, start, near, out _));

            ViewerTestHost.PostPointer(window, control.PageImage, start, ViewerTestHost.WmMouseMove, IntPtr.Zero);
            Assert.Same(HighlightCursor.Marker, control.Viewport.Cursor);

            ViewerTestHost.PostPointer(window, control.PageImage, start, ViewerTestHost.WmLButtonDown, (IntPtr)ViewerTestHost.MkLeft);
            Assert.Same(HighlightCursor.Marker, control.Viewport.Cursor);

            ViewerTestHost.PostPointer(window, control.PageImage, near, ViewerTestHost.WmMouseMove, (IntPtr)ViewerTestHost.MkLeft);
            Assert.Same(HighlightCursor.Marker, control.Viewport.Cursor);

            ViewerTestHost.PostPointer(window, control.PageImage, near, ViewerTestHost.WmLButtonUp, IntPtr.Zero);
            Assert.Same(Cursors.IBeam, control.Viewport.Cursor);
            var stroke = Assert.Single(control.MarkupsOn(1));
            Assert.True(stroke.FreeLine);
            Assert.Empty(stroke.Glyphs);
        });
    }

    [Fact]
    public void Near_text_is_inside_a_glyph_and_open_space_is_not()
    {
        var glyphs = new[] { new Rect(10, 10, 8, 12) };
        Assert.True(HighlightSnap.Near(glyphs, new Point(14, 16)));
        Assert.False(HighlightSnap.Near(glyphs, new Point(40, 40)));
    }

    [Fact]
    public void Pointer_uses_the_ibeam_near_text_and_the_marker_in_open_space()
    {
        WithHello((control, window, glyphs, _) =>
        {
            control.BeginHighlight();
            Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);

            ViewerTestHost.Hover(window, control.PageImage, Center(glyphs[0]));
            Assert.Same(Cursors.IBeam, control.Viewport.Cursor);

            ViewerTestHost.Hover(window, control.PageImage, new Point(8, 70));
            Assert.Same(HighlightCursor.Marker, control.Viewport.Cursor);
        });
    }

    [Fact]
    public void Highlight_band_stays_aligned_when_zoomed()
    {
        WithHello((control, window, glyphs, _) =>
        {
            var drawing = Assert.IsType<DrawingGroup>(Assert.IsType<DrawingImage>(control.PageImage.Source).Drawing);
            control.Zoom = PdfViewerControl.MaxZoom;
            control.UpdateLayout();
            Assert.Same(drawing, Assert.IsType<DrawingImage>(control.PageImage.Source).Drawing);
            var underlay = (UIElement)control.HighlightLayer.Parent;
            Assert.True(
                control.PageHost.Children.IndexOf(underlay) < control.PageHost.Children.IndexOf(control.PageImage),
                "highlight layer is in front of the page");

            var ink = Find(control, glyphs, mark: true);
            var paper = Find(control, glyphs, mark: false);
            var page = new Rect(new Size(control.PageImage.Source.Width, control.PageImage.Source.Height));
            Assert.True(page.Contains(ink), $"page {page} missed ink {ink}");
            Assert.True(page.Contains(paper), $"page {page} missed paper {paper}");
            var inkBefore = Sample(control, ink);
            control.BeginHighlight();
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            ViewerTestHost.Drag(window, control.PageImage, Center(glyphs[0]), Center(glyphs[^1]));

            var text = Assert.Single(control.MarkupsOn(1));
            Assert.False(text.FreeLine);
            Assert.NotEmpty(text.Glyphs);
            AssertSame(Sample(control, ink), inkBefore);
            AssertRed(Sample(control, paper));
        });
    }

    [Fact]
    public void Highlight_ink_stays_under_the_page_text()
    {
        WithHello((control, window, glyphs, _) =>
        {
            control.Zoom = 2;
            control.UpdateLayout();
            var ink = Find(control, glyphs, mark: true);
            var paper = Find(control, glyphs, mark: false);
            var inkBefore = Sample(control, ink);
            control.BeginHighlight();
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            ViewerTestHost.Drag(window, control.PageImage, Center(glyphs[0]), Center(glyphs[^1]));

            var text = Assert.Single(control.MarkupsOn(1));
            Assert.False(text.FreeLine);
            Assert.NotEmpty(text.Glyphs);
            AssertSame(Sample(control, ink), inkBefore);
            AssertRed(Sample(control, paper));

            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            var across = new Point(0, (glyphs[0].Top + glyphs[0].Bottom) / 2);
            var past = new Point(90, across.Y + 4);
            Assert.False(HighlightSnap.TryBounds(glyphs, across, past, out _));
            ViewerTestHost.Drag(window, control.PageImage, across, past);
            var free = control.MarkupsOn(1)[1];
            Assert.True(free.FreeLine);
            Assert.Empty(free.Glyphs);
            Assert.True(CoveredGlyph(control, glyphs), "free-line stroke covered a glyph");
        });
    }

    [Fact]
    public void Drag_creates_a_translucent_highlight_and_text_under_the_pointer_snaps()
    {
        WithHello((control, window, glyphs, line) =>
        {
            control.BeginHighlight();
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = 40;
            var freeStart = new Point(8, 60);
            var freeEnd = new Point(48, 88);
            Assert.False(HighlightSnap.TryBounds(glyphs, freeStart, freeEnd, out _));
            ViewerTestHost.Drag(window, control.PageImage, freeEnd, freeStart);

            var free = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Highlight, free.Kind);
            Assert.True(free.FreeLine);
            Assert.Empty(free.Glyphs);
            MarkupEditTests.AssertNear(free.Start, freeStart);
            MarkupEditTests.AssertNear(free.End, freeEnd);
            Assert.Equal(Colors.Red, free.Color);
            Assert.Equal(40, free.Opacity);
            var center = new Point((freeStart.X + freeEnd.X) / 2, (freeStart.Y + freeEnd.Y) / 2);
            AssertTranslucent(control, center);
            var offStroke = ViewerTestHost.Pixel(control.HighlightLayer, (int)Math.Round(freeEnd.X) - 1, (int)Math.Round(freeStart.Y) + 1);
            Assert.True(offStroke.A < 20, $"free line filled the box {offStroke}");
            MarkupArrowTests.AssertClear(control, new Point(center.X, freeStart.Y - 6));

            var from = Center(glyphs[0]);
            var to = Center(glyphs[^1]);
            Assert.True(HighlightSnap.TryBounds(glyphs, from, to, out _));
            ViewerTestHost.Drag(window, control.PageImage, from, to);
            var marks = control.MarkupsOn(1);
            Assert.Equal(2, marks.Count);
            var text = marks[1];
            Assert.Equal(MarkupKind.Highlight, text.Kind);
            Assert.False(text.FreeLine);
            var band = Assert.Single(text.Glyphs);
            Assert.Equal(line.Left, band.Left);
            Assert.Equal(line.Right, band.Right);
            Assert.Equal(line.Height, band.Height);
            Assert.Equal(line.Top + (line.Height / 4), band.Top);
            MarkupEditTests.AssertNear(text.Start, band.TopLeft);
            MarkupEditTests.AssertNear(text.End, band.BottomRight);
            Assert.True(band.Left < Math.Min(from.X, to.X));
            AssertTranslucent(control, Center(band));

            ViewerTestHost.RaiseKey(control, Key.Escape);
            control.Zoom = 0.25;
            control.UpdateLayout();
            foreach (var pagePoint in new[] { center, Center(line) })
            {
                control.UpdateLayout();
                var onPagePoint = control.PageImage.TranslatePoint(pagePoint, control.PageHost);
                var onMarkup = control.MarkupLayer.TranslatePoint(pagePoint, control.PageHost);
                MarkupEditTests.AssertNear(onMarkup, onPagePoint);
            }

            var onPage = control.PageImage.TranslatePoint(center, control.PageHost);
            Assert.True(onPage.X > 1 && onPage.Y > 1, $"page origin drifted, edge at {onPage}");
            AssertTranslucent(control, center);
        });
    }

    [Fact]
    public void Selection_edits_color_and_opacity_on_the_selected_highlight()
    {
        WithHello((control, window, _, _) =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                control.BeginRectangle();
                Assert.Equal(Visibility.Visible, bar.StrokeProperties.Visibility);
                control.BeginHighlight();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.CloudProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.ArrowProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.OpacitySlider.Visibility);
                Assert.Equal("Highlight", bar.ToolName.Text);
                Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);

                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Opacity = 40.4;
                Assert.Equal(40, control.MarkupProperties.Opacity);
                ViewerTestHost.Drag(window, control.PageImage, new Point(8, 52), new Point(36, 70));
                ViewerTestHost.Drag(window, control.PageImage, new Point(8, 74), new Point(36, 92));
                ViewerTestHost.Drag(window, control.PageImage, new Point(22, 83), new Point(22, 83));
                control.MarkupProperties.Color = Colors.Blue;
                control.MarkupProperties.Opacity = 15;

                var edited = control.MarkupsOn(1);
                Assert.Equal(Colors.Red, edited[0].Color);
                Assert.Equal(40, edited[0].Opacity);
                Assert.Equal(Colors.Blue, edited[1].Color);
                Assert.Equal(15, edited[1].Opacity);
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(40, control.MarkupOpacity);
                Assert.Equal(MarkupKind.Highlight, Assert.Single(control.SelectedMarkups).Kind);
                Assert.Empty(control.SelectedCallouts);
                Assert.Empty(control.SelectedClouds);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(22, 61), new Point(22, 61));
                Assert.Equal(edited[0].Start, Assert.Single(control.SelectedMarkups).Start);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StrokeProperties.Visibility);
                Assert.Equal(Colors.Red, control.MarkupProperties.Color);
                Assert.Equal(40, control.MarkupProperties.Opacity);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 8, 52)));
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 36, 70)));

                ViewerTestHost.RaiseKey(control, Key.Delete);
                Assert.Empty(control.SelectedMarkups);
                var remaining = Assert.Single(control.MarkupsOn(1));
                Assert.Equal(Colors.Blue, remaining.Color);
                Assert.Equal(15, remaining.Opacity);

                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Move_and_resize_keep_the_highlight()
    {
        WithHello((control, window, _, _) =>
        {
            control.BeginHighlight();
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = 40;
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 60), new Point(40, 80));
            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(control.MarkupTool.IsActive);

            ViewerTestHost.Drag(window, control.PageImage, new Point(24, 70), new Point(24, 70));
            Assert.Equal(MarkupKind.Highlight, Assert.Single(control.SelectedMarkups).Kind);
            ViewerTestHost.Drag(window, control.PageImage, new Point(24, 70), new Point(30, 76));
            var moved = Assert.Single(control.MarkupsOn(1));
            MarkupEditTests.AssertNear(moved.Start, new Point(14, 66));
            MarkupEditTests.AssertNear(moved.End, new Point(46, 86));
            Assert.Equal(Colors.Red, moved.Color);
            Assert.Equal(40, moved.Opacity);
            AssertTranslucent(control, new Point(30, 76));

            ViewerTestHost.Drag(window, control.PageImage, moved.End, new Point(moved.End.X + 8, moved.End.Y + 6));
            var resized = Assert.Single(control.MarkupsOn(1));
            MarkupEditTests.AssertNear(resized.Start, new Point(14, 66));
            MarkupEditTests.AssertNear(resized.End, new Point(54, 92));
            Assert.Equal(Colors.Red, resized.Color);
            Assert.Equal(40, resized.Opacity);
            AssertTranslucent(control, new Point(34, 79));
        });
    }

    [Fact]
    public void Highlight_defaults_round_trip_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        var pdf = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            File.WriteAllBytes(pdf, PdfViewerControlTests.HelloPdf());
            ViewerTestHost.RunShown(control =>
            {
                control.Load(pdf);
                var store = new UIPersistence(path);
                MarkupPropertyTests.Await(control.RestoreMarkupDefaultsAsync(store));
                MarkupPropertyTests.Await(control.BeginHighlight());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Opacity = 40;
                MarkupPropertyTests.WaitForStored(path, store, MarkupToolKind.Highlight, Colors.Red, control.MarkupThickness, 40);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(pdf);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        MarkupPropertyTests.Await(next.BeginHighlight());
                        Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                        Assert.Equal(40, next.MarkupProperties.Opacity);
                        ViewerTestHost.Drag(host, next.PageImage, new Point(8, 60), new Point(40, 80));
                        var highlight = Assert.Single(next.MarkupsOn(1));
                        Assert.Equal(MarkupKind.Highlight, highlight.Kind);
                        Assert.Equal(Colors.Red, highlight.Color);
                        Assert.Equal(40, highlight.Opacity);
                        MarkupEditTests.AssertNear(highlight.Start, new Point(8, 60));
                        MarkupEditTests.AssertNear(highlight.End, new Point(40, 80));
                        AssertTranslucent(next, new Point(24, 70));
                    }
                    finally
                    {
                        host.Close();
                    }
                }
                finally
                {
                    next.Dispose();
                }
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(pdf))
            {
                File.Delete(pdf);
            }
        }
    }

    private static void WithHello(Action<PdfViewerControl, Window, Rect[], Rect> action)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            File.WriteAllBytes(path, PdfViewerControlTests.HelloPdf());
            var glyphs = Glyphs(path);
            Assert.NotEmpty(glyphs);
            Rect line;
            using (var vector = new VectorPage())
            {
                vector.Open(path);
                line = Assert.Single(vector.Fragments(1)).LineBox;
            }

            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                action(control, Window.GetWindow(control)!, glyphs, line);
            }, null, 640, 640);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static PageFragment Fragment(IReadOnlyList<PageFragment> fragments, string text)
    {
        foreach (var fragment in fragments)
        {
            if (fragment.Text == text)
            {
                return fragment;
            }
        }

        throw new InvalidOperationException("Missing fragment " + text);
    }

    private static List<Rect> LineBoxes(IReadOnlyList<PageFragment> fragments)
    {
        var lines = new List<Rect>();
        foreach (var fragment in fragments)
        {
            if (fragment.LineBox.IsEmpty || lines.Contains(fragment.LineBox))
            {
                continue;
            }

            lines.Add(fragment.LineBox);
        }

        return lines;
    }

    private static Rect[] Glyphs(string path)
    {
        var chars = PageText.Chars(File.ReadAllBytes(path), 1, 1);
        var glyphs = new Rect[chars.Count];
        for (var index = 0; index < chars.Count; index++)
        {
            glyphs[index] = chars[index].Bounds;
        }

        return glyphs;
    }

    private static Point Center(Rect bounds)
    {
        return new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    }

    private static Point Gap(Rect[] glyphs, Rect band)
    {
        for (var index = 1; index < glyphs.Length; index++)
        {
            if (glyphs[index].Left <= glyphs[index - 1].Right)
            {
                continue;
            }

            var gap = new Point((glyphs[index - 1].Right + glyphs[index].Left) / 2, band.Top + (band.Height / 2));
            if (!ContainsGlyph(glyphs, gap))
            {
                return gap;
            }
        }

        throw new InvalidOperationException("The text line has no gap between glyph boxes.");
    }

    private static bool ContainsGlyph(Rect[] glyphs, Point point)
    {
        foreach (var glyph in glyphs)
        {
            if (glyph.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private static void AssertTranslucent(PdfViewerControl control, Point point)
    {
        var color = ViewerTestHost.Pixel(control.HighlightLayer, (int)Math.Round(point.X), (int)Math.Round(point.Y));
        Assert.True(
            color.A > 40 && color.A < 200 && color.R > color.G && color.R > color.B && color.G < 80,
            $"translucent highlight {point}={color}");
    }

    private static Point Find(PdfViewerControl control, Rect[] glyphs, bool mark)
    {
        var bitmap = PageBitmap(control.PageImage.Source);
        var scaleX = bitmap.PixelWidth / control.PageImage.ActualWidth;
        var scaleY = bitmap.PixelHeight / control.PageImage.ActualHeight;
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        foreach (var glyph in glyphs)
        {
            var left = Math.Max(0, (int)Math.Floor(glyph.Left * scaleX));
            var right = Math.Min(bitmap.PixelWidth - 1, (int)Math.Ceiling(glyph.Right * scaleX));
            var top = Math.Max(0, (int)Math.Floor(glyph.Top * scaleY));
            var bottom = Math.Min(bitmap.PixelHeight - 1, (int)Math.Ceiling(glyph.Bottom * scaleY));
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    var index = (y * stride) + (x * 4);
                    var alpha = pixels[index + 3];
                    var paper = alpha < 16;
                    var painted = alpha > 200 && (pixels[index] < 250 || pixels[index + 1] < 250 || pixels[index + 2] < 250);
                    if ((mark && painted) || (!mark && paper))
                    {
                        return new Point((x + 0.5) / scaleX, (y + 0.5) / scaleY);
                    }
                }
            }
        }

        throw new InvalidOperationException(mark ? "No glyph ink was found." : "No paper pixel was found inside a glyph box.");
    }

    private static BitmapSource PageBitmap(ImageSource? source)
    {
        var drawing = Assert.IsType<DrawingImage>(source);
        var width = Math.Max(1, (int)Math.Ceiling(drawing.Width));
        var height = Math.Max(1, (int)Math.Ceiling(drawing.Height));
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(drawing.Drawing);
        }

        var bitmap = new RenderTargetBitmap(width, height, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static bool CoveredGlyph(PdfViewerControl control, Rect[] glyphs)
    {
        foreach (var glyph in glyphs)
        {
            var left = (int)Math.Floor(glyph.Left);
            var right = (int)Math.Ceiling(glyph.Right);
            var top = (int)Math.Floor(glyph.Top);
            var bottom = (int)Math.Ceiling(glyph.Bottom);
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    var ink = ViewerTestHost.Pixel(control.HighlightLayer, x, y);
                    var shown = Sample(control, new Point(x, y));
                    if (ink.A > 200 && ink.R > 180 && ink.G < 40 && shown.A > 200 && shown.R < shown.G + 50)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static Color Sample(PdfViewerControl control, Point pagePoint)
    {
        control.UpdateLayout();
        var at = control.PageImage.TranslatePoint(pagePoint, control.PageHost);
        return ViewerTestHost.Pixel(control.PageHost, (int)Math.Round(at.X), (int)Math.Round(at.Y));
    }

    private static void AssertSame(Color actual, Color expected)
    {
        Assert.True(
            Math.Abs(actual.R - expected.R) < 24
            && Math.Abs(actual.G - expected.G) < 24
            && Math.Abs(actual.B - expected.B) < 24,
            $"glyph changed from {expected} to {actual}");
    }

    private static void AssertRed(Color color)
    {
        Assert.True(color.A > 200 && color.R > 180 && color.G < 80 && color.B < 80, $"paper stayed bare {color}");
    }
}
