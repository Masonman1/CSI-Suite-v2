using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupArrowTests
{
    [Fact]
    public void Head_size_rejects_a_non_positive_value()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PdfMarkup(MarkupKind.Arrow, 1, new Point(0, 0), new Point(10, 0), Colors.Red, 2, PdfMarkup.MaximumOpacity, ArrowEnds.End, ArrowHead.Filled, 0));
        var arrow = new PdfMarkup(MarkupKind.Arrow, 1, new Point(0, 0), new Point(10, 0), Colors.Red, 2, PdfMarkup.MaximumOpacity);
        Assert.Equal(ArrowEnds.End, arrow.Ends);
        Assert.Equal(ArrowHead.Filled, arrow.Head);
        Assert.Equal(ArrowEnd.DefaultSize, arrow.HeadSize);
        Assert.Throws<ArgumentOutOfRangeException>(() => arrow.With(ArrowEnds.Both, ArrowHead.Open, -1));
    }

    [Fact]
    public void Hit_testing_and_handles_use_the_line_body()
    {
        var arrow = new PdfMarkup(
            MarkupKind.Arrow,
            1,
            new Point(16, 40),
            new Point(80, 40),
            Colors.Red,
            2,
            PdfMarkup.MaximumOpacity,
            ArrowEnds.Both,
            ArrowHead.Filled,
            20);
        Assert.True(arrow.UsesLineBody);
        Assert.True(arrow.HasHandle(MarkupHandle.Start));
        Assert.True(arrow.HasHandle(MarkupHandle.End));
        Assert.False(arrow.HasHandle(MarkupHandle.North));
        Assert.True(MarkupSession.Hits(arrow, new Point(48, 40)));
        Assert.False(MarkupSession.Hits(arrow, Inside(arrow.End, arrow.Start, arrow.HeadSize)));
        Assert.True(MarkupSession.TryHitHandle(arrow, arrow.End, 8, out var end));
        Assert.Equal(MarkupHandle.End, end);

        var moved = arrow.With(new Vector(4, 6));
        Assert.Equal(arrow.Ends, moved.Ends);
        Assert.Equal(arrow.Head, moved.Head);
        Assert.Equal(arrow.HeadSize, moved.HeadSize);
        Assert.Equal(new Point(20, 46), moved.Start);
        Assert.Equal(new Point(84, 46), moved.End);

        var resized = arrow.With(MarkupHandle.End, new Vector(-20, 0), new Size(96, 96));
        Assert.Equal(arrow.Start, resized.Start);
        Assert.Equal(new Point(60, 40), resized.End);
        Assert.Equal(arrow.Ends, resized.Ends);
        Assert.Equal(arrow.Head, resized.Head);
        Assert.Equal(arrow.HeadSize, resized.HeadSize);
    }

    [Fact]
    public void End_style_edits_update_the_overlay()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginArrow();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            control.MarkupProperties.Ends = ArrowEnds.End;
            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.HeadSize = 28;
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 40), new Point(88, 40));

            var arrow = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Arrow, arrow.Kind);
            MarkupEditTests.AssertNear(arrow.Start, new Point(8, 40));
            MarkupEditTests.AssertNear(arrow.End, new Point(88, 40));
            var endInside = Body(arrow.End, arrow.Start, arrow.HeadSize);
            var startInside = Body(arrow.Start, arrow.End, arrow.HeadSize);
            var edge = Edge(arrow.End, arrow.Start, arrow.HeadSize);
            AssertRed(control, endInside);
            AssertClear(control, startInside);

            ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 40));
            control.MarkupProperties.Ends = ArrowEnds.Start;
            arrow = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(ArrowEnds.Start, arrow.Ends);
            Assert.Equal(ArrowHead.Filled, arrow.Head);
            Assert.Equal(28, arrow.HeadSize);
            AssertClear(control, endInside);
            AssertRed(control, startInside);

            control.MarkupProperties.Ends = ArrowEnds.Both;
            Assert.Equal(ArrowEnds.Both, Assert.Single(control.MarkupsOn(1)).Ends);
            AssertRed(control, endInside);
            AssertRed(control, startInside);

            control.MarkupProperties.Head = ArrowHead.Open;
            Assert.Equal(ArrowHead.Open, Assert.Single(control.MarkupsOn(1)).Head);
            AssertClear(control, endInside);
            AssertClear(control, startInside);
            AssertRed(control, edge);

            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.HeadSize = 10;
            arrow = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(ArrowHead.Filled, arrow.Head);
            Assert.Equal(10, arrow.HeadSize);
            Assert.Equal(ArrowEnds.Both, arrow.Ends);
            AssertClear(control, endInside);
            AssertRed(control, Placed(arrow.End, arrow.Start, arrow.HeadSize, arrow.HeadSize * 0.7, arrow.HeadSize * 0.2));

            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 72), new Point(88, 72));
            var markups = control.MarkupsOn(1);
            Assert.Equal(2, markups.Count);
            Assert.Equal(10, markups[0].HeadSize);
            Assert.Equal(ArrowEnds.Both, markups[0].Ends);
            Assert.Equal(ArrowHead.Filled, markups[0].Head);
            Assert.Equal(28, markups[1].HeadSize);
            Assert.Equal(ArrowEnds.End, markups[1].Ends);
            Assert.Equal(ArrowHead.Filled, markups[1].Head);
        });
    }

    [Fact]
    public void Selection_and_property_bar_show_arrow_properties()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                Assert.Equal(Visibility.Collapsed, bar.ArrowProperties.Visibility);
                control.BeginLine();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.ArrowProperties.Visibility);
                Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);

                control.BeginArrow();
                Assert.Equal("Arrow", bar.ToolName.Text);
                Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(ArrowEnds.End, bar.EndsBox.SelectedItem);
                Assert.Equal(ArrowHead.Filled, bar.HeadBox.SelectedItem);
                Assert.Equal(ArrowEnd.DefaultSize, control.MarkupProperties.HeadSize);

                control.MarkupProperties.HeadSize = 12.6;
                Assert.Equal(13, control.MarkupProperties.HeadSize);
                control.MarkupProperties.HeadSize = -1;
                Assert.Equal(13, control.MarkupProperties.HeadSize);

                bar.EndsBox.SelectedItem = ArrowEnds.Both;
                bar.HeadBox.SelectedItem = ArrowHead.Open;
                bar.SizeSlider.Value = 18;
                Assert.Equal(ArrowEnds.Both, control.MarkupProperties.Ends);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.Equal(18, control.MarkupProperties.HeadSize);

                ViewerTestHost.Drag(window, control.PageImage, new Point(16, 40), new Point(80, 40));
                var arrow = Assert.Single(control.MarkupsOn(1));
                Assert.Equal(ArrowEnds.Both, arrow.Ends);
                Assert.Equal(ArrowHead.Open, arrow.Head);
                Assert.Equal(18, arrow.HeadSize);

                ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 40));
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(ArrowEnds.Both, control.MarkupProperties.Ends);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.Equal(18, control.MarkupProperties.HeadSize);
                bar.EndsBox.SelectedItem = ArrowEnds.Start;
                bar.SizeSlider.Value = 14;
                arrow = Assert.Single(control.MarkupsOn(1));
                Assert.Equal(ArrowEnds.Start, arrow.Ends);
                Assert.Equal(14, arrow.HeadSize);
                Assert.Equal(ArrowHead.Open, arrow.Head);

                ViewerTestHost.Drag(window, control.PageImage, new Point(16, 70), new Point(80, 70));
                var markups = control.MarkupsOn(1);
                Assert.Equal(ArrowEnds.Start, markups[0].Ends);
                Assert.Equal(14, markups[0].HeadSize);
                Assert.Equal(ArrowEnds.Both, markups[1].Ends);
                Assert.Equal(18, markups[1].HeadSize);
                Assert.Equal(ArrowHead.Open, markups[1].Head);

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 40));
                Assert.Equal(ArrowEnds.Start, Assert.Single(control.SelectedMarkups).Ends);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(ArrowEnds.Start, control.MarkupProperties.Ends);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.Equal(14, control.MarkupProperties.HeadSize);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 16, 38)));

                ViewerTestHost.Drag(window, control.PageImage, Inside(markups[0].End, markups[0].Start, markups[0].HeadSize), Inside(markups[0].End, markups[0].Start, markups[0].HeadSize));
                Assert.Empty(control.SelectedMarkups);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 40));
                ViewerTestHost.RaiseKey(control, Key.Delete);
                Assert.Empty(control.SelectedMarkups);
                Assert.Single(control.MarkupsOn(1));

                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Move_and_resize_keep_the_arrowheads()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginArrow();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupProperties.Ends = ArrowEnds.End;
            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.HeadSize = 20;
            ViewerTestHost.Drag(window, control.PageImage, new Point(16, 40), new Point(80, 40));

            var before = Inside(new Point(80, 40), new Point(16, 40), 20);
            AssertRed(control, before);
            ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 40));
            ViewerTestHost.Drag(window, control.PageImage, new Point(48, 40), new Point(48, 58));

            var moved = Assert.Single(control.MarkupsOn(1));
            MarkupEditTests.AssertNear(moved.Start, new Point(16, 58));
            MarkupEditTests.AssertNear(moved.End, new Point(80, 58));
            Assert.Equal(ArrowEnds.End, moved.Ends);
            Assert.Equal(ArrowHead.Filled, moved.Head);
            Assert.Equal(20, moved.HeadSize);
            AssertClear(control, before);
            AssertRed(control, Inside(moved.End, moved.Start, moved.HeadSize));

            ViewerTestHost.Drag(window, control.PageImage, new Point(80, 58), new Point(60, 58));
            var resized = Assert.Single(control.MarkupsOn(1));
            MarkupEditTests.AssertNear(resized.Start, new Point(16, 58));
            MarkupEditTests.AssertNear(resized.End, new Point(60, 58));
            Assert.Equal(ArrowEnds.End, resized.Ends);
            Assert.Equal(ArrowHead.Filled, resized.Head);
            Assert.Equal(20, resized.HeadSize);
            AssertClear(control, Inside(moved.End, moved.Start, moved.HeadSize));
            AssertRed(control, Inside(resized.End, resized.Start, resized.HeadSize));
        });
    }

    [Fact]
    public void Arrow_defaults_round_trip_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                MarkupPropertyTests.Await(control.RestoreMarkupDefaultsAsync(store));
                MarkupPropertyTests.Await(control.BeginArrow());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Ends = ArrowEnds.Both;
                control.MarkupProperties.Head = ArrowHead.Open;
                control.MarkupProperties.HeadSize = 28;
                MarkupPropertyTests.WaitForStored(
                    path,
                    store,
                    MarkupToolKind.Arrow,
                    Colors.Red,
                    MarkupMode.DefaultThickness,
                    PdfMarkup.MaximumOpacity,
                    ArrowEnds.Both,
                    ArrowHead.Open,
                    28);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        MarkupPropertyTests.Await(next.BeginArrow());
                        Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                        Assert.Equal(ArrowEnds.Both, next.MarkupProperties.Ends);
                        Assert.Equal(ArrowHead.Open, next.MarkupProperties.Head);
                        Assert.Equal(28, next.MarkupProperties.HeadSize);
                        ViewerTestHost.Drag(host, next.PageImage, new Point(16, 40), new Point(80, 40));
                        var arrow = Assert.Single(next.MarkupsOn(1));
                        Assert.Equal(MarkupKind.Arrow, arrow.Kind);
                        Assert.Equal(Colors.Red, arrow.Color);
                        Assert.Equal(ArrowEnds.Both, arrow.Ends);
                        Assert.Equal(ArrowHead.Open, arrow.Head);
                        Assert.Equal(28, arrow.HeadSize);
                        AssertRed(next, Edge(arrow.End, arrow.Start, arrow.HeadSize));
                        AssertRed(next, Edge(arrow.Start, arrow.End, arrow.HeadSize));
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
        }
    }

    private static Point Inside(Point tip, Point away, double size)
    {
        return Placed(tip, away, size, size * 0.9, size * 0.35);
    }

    private static Point Body(Point tip, Point away, double size)
    {
        return Placed(tip, away, size, size - 4, 8);
    }

    internal static Point Placed(Point tip, Point away, double size, double along, double side)
    {
        Assert.True(ArrowFigure.TryWing(tip, away, size, out var wing));
        var midX = (wing.Left.X + wing.Right.X) / 2;
        var midY = (wing.Left.Y + wing.Right.Y) / 2;
        var backX = midX - tip.X;
        var backY = midY - tip.Y;
        var back = Math.Sqrt((backX * backX) + (backY * backY));
        var sideX = wing.Left.X - midX;
        var sideY = wing.Left.Y - midY;
        var span = Math.Sqrt((sideX * sideX) + (sideY * sideY));
        return new Point(
            tip.X + (backX / back * along) + (sideX / span * side),
            tip.Y + (backY / back * along) + (sideY / span * side));
    }

    private static Point Edge(Point tip, Point away, double size)
    {
        Assert.True(ArrowFigure.TryWing(tip, away, size, out var wing));
        return new Point(
            (tip.X * 0.30) + (wing.Left.X * 0.70),
            (tip.Y * 0.30) + (wing.Left.Y * 0.70));
    }

    internal static void AssertRed(PdfViewerControl control, Point point)
    {
        var color = ViewerTestHost.Pixel(control.MarkupLayer, (int)Math.Round(point.X), (int)Math.Round(point.Y));
        Assert.True(color.A > 200 && color.R > 180 && color.G < 40 && color.B < 40, $"red {point}={color}");
    }

    internal static void AssertClear(PdfViewerControl control, Point point)
    {
        var color = ViewerTestHost.Pixel(control.MarkupLayer, (int)Math.Round(point.X), (int)Math.Round(point.Y));
        Assert.True(color.A < 20, $"clear {point}={color}");
    }
}
