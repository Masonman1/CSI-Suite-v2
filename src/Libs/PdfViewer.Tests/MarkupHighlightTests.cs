using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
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
        Assert.Equal(glyphs[0], one);

        Assert.True(HighlightSnap.TryBounds(glyphs, new Point(14, 16), new Point(30, 16), out var line));
        Assert.Equal(new Rect(10, 10, 24, 12), line);
        Assert.True(line.Left < 14);
        Assert.True(line.Right > 30);
    }

    [Fact]
    public void Drag_creates_a_translucent_highlight_and_text_under_the_pointer_snaps()
    {
        WithHello((control, window, glyphs) =>
        {
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = 40;
            control.BeginHighlight();
            var freeStart = new Point(8, 60);
            var freeEnd = new Point(48, 88);
            Assert.False(HighlightSnap.TryBounds(glyphs, freeStart, freeEnd, out _));
            ViewerTestHost.Drag(window, control.PageImage, freeEnd, freeStart);

            var free = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Highlight, free.Kind);
            MarkupEditTests.AssertNear(free.Start, freeStart);
            MarkupEditTests.AssertNear(free.End, freeEnd);
            Assert.Equal(Colors.Red, free.Color);
            Assert.Equal(40, free.Opacity);
            var center = new Point((freeStart.X + freeEnd.X) / 2, (freeStart.Y + freeEnd.Y) / 2);
            AssertTranslucent(control, center);
            MarkupArrowTests.AssertClear(control, new Point(center.X, freeStart.Y - 6));

            var from = Center(glyphs[0]);
            var to = Center(glyphs[^1]);
            Assert.True(HighlightSnap.TryBounds(glyphs, from, to, out var snapped));
            ViewerTestHost.Drag(window, control.PageImage, from, to);
            var marks = control.MarkupsOn(1);
            Assert.Equal(2, marks.Count);
            var text = marks[1];
            Assert.Equal(MarkupKind.Highlight, text.Kind);
            MarkupEditTests.AssertNear(text.Start, snapped.TopLeft);
            MarkupEditTests.AssertNear(text.End, snapped.BottomRight);
            Assert.True(snapped.Left < Math.Min(from.X, to.X));
            AssertTranslucent(control, Center(snapped));

            ViewerTestHost.RaiseKey(control, Key.Escape);
            control.Zoom = 0.25;
            control.UpdateLayout();
            foreach (var pagePoint in new[] { center, Center(snapped) })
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
        WithHello((control, window, _) =>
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
        WithHello((control, window, _) =>
        {
            control.MarkupColor = Colors.Red;
            control.MarkupOpacity = 40;
            control.BeginHighlight();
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
                control.BeginHighlight();
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Opacity = 40;
                MarkupPropertyTests.WaitForStored(path, store, Colors.Red, control.MarkupThickness, 40);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                    Assert.Equal(40, next.MarkupProperties.Opacity);

                    next.Load(pdf);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        next.BeginHighlight();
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

    private static void WithHello(Action<PdfViewerControl, Window, Rect[]> action)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            File.WriteAllBytes(path, PdfViewerControlTests.HelloPdf());
            var glyphs = Glyphs(path);
            Assert.NotEmpty(glyphs);
            ViewerTestHost.RunShown(control =>
            {
                control.Load(path);
                control.UpdateLayout();
                action(control, Window.GetWindow(control)!, glyphs);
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

    private static void AssertTranslucent(PdfViewerControl control, Point point)
    {
        var color = ViewerTestHost.Pixel(control.MarkupLayer, (int)Math.Round(point.X), (int)Math.Round(point.Y));
        Assert.True(
            color.A > 40 && color.A < 200 && color.R > color.G && color.R > color.B && color.G < 80,
            $"translucent highlight {point}={color}");
    }
}
