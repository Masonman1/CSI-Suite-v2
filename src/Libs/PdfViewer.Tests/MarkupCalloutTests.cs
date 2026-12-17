using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupCalloutTests
{
    [Fact]
    public void Create_callout_and_second_leader_both_render()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupOpacity = PdfMarkup.MaximumOpacity;
            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.Ends = ArrowEnds.End;
            control.MarkupProperties.HeadSize = 20;
            ViewerTestHost.Drag(window, control.PageImage, new Point(18, 18), new Point(50, 40));
            ViewerTestHost.Drag(window, control.PageImage, new Point(82, 70), new Point(82, 70));
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 74), new Point(8, 74));

            var callout = Assert.Single(control.CalloutsOn(1));
            Assert.Equal(2, callout.Leaders.Count);
            MarkupEditTests.AssertNear(callout.Start, new Point(18, 18));
            MarkupEditTests.AssertNear(callout.End, new Point(50, 40));
            MarkupEditTests.AssertNear(callout.Leaders[0], new Point(82, 70));
            MarkupEditTests.AssertNear(callout.Leaders[1], new Point(8, 74));
            MarkupArrowTests.AssertRed(control, Head(callout, 0));
            MarkupArrowTests.AssertRed(control, Head(callout, 1));
            MarkupArrowTests.AssertRed(control, new Point(24, 18));

            ViewerTestHost.Drag(window, control.PageImage, new Point(34, 29), new Point(34, 29));
            var editor = Assert.Single(control.PageHost.Children.OfType<PageSlot>().SelectMany(slot => slot.Children.OfType<TextBox>()));
            editor.Text = "Note";
            ViewerTestHost.RaiseKey(control, Key.Enter);
            callout = Assert.Single(control.CalloutsOn(1));
            Assert.Equal("Note", callout.Text);
            Assert.Equal(2, callout.Leaders.Count);
            Assert.Empty(control.TextMarkupsOn(1));

            ViewerTestHost.RaiseKey(control, Key.Escape);
            control.Zoom = 0.25;
            control.UpdateLayout();
            var onPage = control.PageImage.TranslatePoint(new Point(24, 18), control.PageHost);
            var onMarkup = control.MarkupLayer.TranslatePoint(new Point(24, 18), control.PageHost);
            MarkupEditTests.AssertNear(onMarkup, onPage);
            Assert.True(onPage.X > 1 && onPage.Y > 1, $"page origin drifted, edge at {onPage}");
            MarkupArrowTests.AssertRed(control, new Point(24, 18));
        }, null, 640, 640);
    }

    [Fact]
    public void Selection_shows_callout_properties_and_edits_only_the_selected_callout()
    {
        ViewerTestHost.RunShown(control =>
        {
            MarkupPropertyTests.ShowBar(control, bar =>
            {
                var window = Window.GetWindow(control)!;
                control.BeginCallout();
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Visible, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal("Callout", bar.ToolName.Text);
                Assert.Equal(Cursors.Arrow, control.Viewport.Cursor);

                control.MarkupProperties.FontSize = 12.6;
                Assert.Equal(13, control.MarkupProperties.FontSize);
                control.MarkupProperties.FontSize = -1;
                Assert.Equal(13, control.MarkupProperties.FontSize);
                Assert.Equal("13", bar.FontBox.Text);
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Thickness = 4;
                control.MarkupProperties.Ends = ArrowEnds.End;
                control.MarkupProperties.Head = ArrowHead.Filled;
                control.MarkupProperties.HeadSize = 16;
                ViewerTestHost.Drag(window, control.PageImage, new Point(12, 12), new Point(40, 32));
                ViewerTestHost.Drag(window, control.PageImage, new Point(78, 20), new Point(78, 20));
                ViewerTestHost.Drag(window, control.PageImage, new Point(12, 48), new Point(40, 68));
                ViewerTestHost.Drag(window, control.PageImage, new Point(78, 80), new Point(78, 80));

                var placed = control.CalloutsOn(1);
                Assert.Equal(2, placed.Count);
                Assert.Equal(13, placed[0].FontSize);
                Assert.Equal(Colors.Red, placed[0].Color);
                Assert.Equal(4, placed[0].Thickness);
                Assert.Equal(ArrowHead.Filled, placed[0].Head);
                Assert.Equal(16, placed[0].HeadSize);

                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                bar.FontSlider.Value = 20;
                control.MarkupProperties.Color = Colors.Blue;
                control.MarkupProperties.Thickness = 7;
                bar.HeadBox.SelectedItem = ArrowHead.Open;
                bar.EndsBox.SelectedItem = ArrowEnds.Both;
                bar.SizeSlider.Value = 14;

                var edited = control.CalloutsOn(1);
                Assert.Equal(13, edited[0].FontSize);
                Assert.Equal(Colors.Red, edited[0].Color);
                Assert.Equal(4, edited[0].Thickness);
                Assert.Equal(ArrowHead.Filled, edited[0].Head);
                Assert.Equal(ArrowEnds.End, edited[0].Ends);
                Assert.Equal(16, edited[0].HeadSize);
                Assert.Equal(20, edited[1].FontSize);
                Assert.Equal(Colors.Blue, edited[1].Color);
                Assert.Equal(7, edited[1].Thickness);
                Assert.Equal(ArrowHead.Open, edited[1].Head);
                Assert.Equal(ArrowEnds.Both, edited[1].Ends);
                Assert.Equal(14, edited[1].HeadSize);
                Assert.Equal(Colors.Red, control.MarkupColor);
                Assert.Equal(4, control.MarkupThickness);
                Assert.Equal(13, control.MarkupFontSize);
                Assert.Equal(20, control.MarkupProperties.FontSize);
                Assert.Equal(Colors.Blue, control.MarkupProperties.Color);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.Single(control.SelectedCallouts);
                Assert.Empty(control.SelectedMarkups);

                PdfViewerControlTests.Click(bar.StopButton);
                Assert.False(control.MarkupTool.IsActive);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);

                PdfViewerControlTests.Click(control.SelectButton);
                ViewerTestHost.Drag(window, control.PageImage, new Point(26, 58), new Point(26, 58));
                Assert.Equal(Colors.Blue, Assert.Single(control.SelectedCallouts).Color);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(20, control.MarkupProperties.FontSize);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 12, 46)));
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, 78, 78)));

                ViewerTestHost.RaiseKey(control, Key.Delete);
                Assert.Empty(control.SelectedCallouts);
                Assert.Single(control.CalloutsOn(1));
                Assert.Equal(Colors.Red, control.CalloutsOn(1)[0].Color);

                ViewerTestHost.RaiseKey(control, Key.Escape);
                Assert.Equal(Visibility.Collapsed, bar.Body.Visibility);
            });
        });
    }

    [Fact]
    public void Move_and_resize_keep_leaders_attached()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupProperties.HeadSize = 12;
            ViewerTestHost.Drag(window, control.PageImage, new Point(18, 18), new Point(50, 40));
            ViewerTestHost.Drag(window, control.PageImage, new Point(82, 70), new Point(82, 70));
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 74), new Point(8, 74));
            PdfViewerControlTests.Click(control.SelectButton);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(control.MarkupTool.IsActive);

            ViewerTestHost.Drag(window, control.PageImage, new Point(34, 29), new Point(34, 29));
            Assert.Single(control.SelectedCallouts);
            ViewerTestHost.Drag(window, control.PageImage, new Point(34, 29), new Point(40, 37));

            var moved = Assert.Single(control.CalloutsOn(1));
            MarkupEditTests.AssertNear(moved.Start, new Point(24, 26));
            MarkupEditTests.AssertNear(moved.End, new Point(56, 48));
            MarkupEditTests.AssertNear(moved.Leaders[0], new Point(88, 78));
            MarkupEditTests.AssertNear(moved.Leaders[1], new Point(14, 82));
            AssertAttached(moved);

            ViewerTestHost.Drag(window, control.PageImage, new Point(56, 48), new Point(64, 56));
            var resized = Assert.Single(control.CalloutsOn(1));
            MarkupEditTests.AssertNear(resized.Start, new Point(24, 26));
            MarkupEditTests.AssertNear(resized.End, new Point(64, 56));
            MarkupEditTests.AssertNear(resized.Leaders[0], new Point(88, 78));
            MarkupEditTests.AssertNear(resized.Leaders[1], new Point(14, 82));
            AssertAttached(resized);

            ViewerTestHost.Drag(window, control.PageImage, new Point(88, 78), new Point(76, 70));
            var tipped = Assert.Single(control.CalloutsOn(1));
            MarkupEditTests.AssertNear(tipped.Start, new Point(24, 26));
            MarkupEditTests.AssertNear(tipped.End, new Point(64, 56));
            MarkupEditTests.AssertNear(tipped.Leaders[0], new Point(76, 70));
            MarkupEditTests.AssertNear(tipped.Leaders[1], new Point(14, 82));
            AssertAttached(tipped);
            MarkupArrowTests.AssertRed(control, Head(tipped, 0));
            MarkupArrowTests.AssertRed(control, Head(tipped, 1));
        });
    }

    [Fact]
    public void Callout_defaults_round_trip_through_UIPersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            ViewerTestHost.RunShown(control =>
            {
                var store = new UIPersistence(path);
                MarkupPropertyTests.Await(control.RestoreMarkupDefaultsAsync(store));
                MarkupPropertyTests.Await(control.BeginCallout());
                control.MarkupProperties.Color = Colors.Red;
                control.MarkupProperties.Thickness = 5;
                control.MarkupProperties.FontSize = 18;
                control.MarkupProperties.Ends = ArrowEnds.Both;
                control.MarkupProperties.Head = ArrowHead.Open;
                control.MarkupProperties.HeadSize = 22;
                MarkupPropertyTests.WaitForStored(
                    path,
                    store,
                    MarkupToolKind.Callout,
                    Colors.Red,
                    5,
                    PdfMarkup.MaximumOpacity,
                    ArrowEnds.Both,
                    ArrowHead.Open,
                    22);

                var next = new PdfViewerControl();
                try
                {
                    MarkupPropertyTests.Await(next.RestoreMarkupDefaultsAsync(store));
                    next.Load(ViewerTestHost.SamplePath);
                    var host = ViewerTestHost.Show(next);
                    try
                    {
                        MarkupPropertyTests.Await(next.BeginCallout());
                        Assert.Equal(Colors.Red, next.MarkupProperties.Color);
                        Assert.Equal(5, next.MarkupProperties.Thickness);
                        Assert.Equal(18, next.MarkupProperties.FontSize);
                        Assert.Equal(ArrowEnds.Both, next.MarkupProperties.Ends);
                        Assert.Equal(ArrowHead.Open, next.MarkupProperties.Head);
                        Assert.Equal(22, next.MarkupProperties.HeadSize);
                        ViewerTestHost.Drag(host, next.PageImage, new Point(18, 18), new Point(50, 40));
                        ViewerTestHost.Drag(host, next.PageImage, new Point(82, 70), new Point(82, 70));
                        var callout = Assert.Single(next.CalloutsOn(1));
                        Assert.Equal(Colors.Red, callout.Color);
                        Assert.Equal(5, callout.Thickness);
                        Assert.Equal(18, callout.FontSize);
                        Assert.Equal(ArrowEnds.Both, callout.Ends);
                        Assert.Equal(ArrowHead.Open, callout.Head);
                        Assert.Equal(22, callout.HeadSize);
                        MarkupArrowTests.AssertRed(next, Edge(callout, 0));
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

    private static void AssertAttached(CalloutMarkup callout)
    {
        var box = new Rect(callout.Start, callout.End);
        foreach (var tip in callout.Leaders)
        {
            var anchor = CalloutLayout.Attachment(box, tip);
            Assert.True(
                Math.Abs(anchor.X - box.Left) < 0.01
                    || Math.Abs(anchor.X - box.Right) < 0.01
                    || Math.Abs(anchor.Y - box.Top) < 0.01
                    || Math.Abs(anchor.Y - box.Bottom) < 0.01,
                $"leader {tip} left the box at {anchor}");
        }
    }

    private static Point Head(CalloutMarkup callout, int index)
    {
        var arrow = CalloutLayout.Arrow(callout, callout.Leaders[index]);
        return MarkupArrowTests.Placed(arrow.End, arrow.Start, callout.HeadSize, callout.HeadSize * 0.7, callout.HeadSize * 0.2);
    }

    private static Point Edge(CalloutMarkup callout, int index)
    {
        var arrow = CalloutLayout.Arrow(callout, callout.Leaders[index]);
        Assert.True(ArrowFigure.TryWing(arrow.End, arrow.Start, callout.HeadSize, out var wing));
        return new Point((arrow.End.X * 0.30) + (wing.Left.X * 0.70), (arrow.End.Y * 0.30) + (wing.Left.Y * 0.70));
    }

}
