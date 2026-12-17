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
    public void Elastic_placement_enters_text_and_escape_cancels()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            var tip = new Point(70, 64);
            var box = new Point(8, 8);
            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 4;
            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.Ends = ArrowEnds.End;
            control.MarkupProperties.HeadSize = 16;
            ViewerTestHost.Drag(window, control.PageImage, tip, tip);
            ViewerTestHost.Hover(window, control.PageImage, box);

            var ghost = Expected(control, 1, box, tip);
            MarkupArrowTests.AssertRed(control, new Point(ghost.Start.X + 6, ghost.Start.Y));
            MarkupArrowTests.AssertRed(control, Head(ghost, 0));
            Assert.Empty(control.CalloutsOn(1));

            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(control.MarkupTool.IsActive);
            Assert.Empty(control.CalloutsOn(1));
            MarkupArrowTests.AssertClear(control, new Point(ghost.Start.X + 6, ghost.Start.Y));

            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 4;
            control.MarkupProperties.Head = ArrowHead.Filled;
            control.MarkupProperties.Ends = ArrowEnds.End;
            control.MarkupProperties.HeadSize = 16;
            ViewerTestHost.Drag(window, control.PageImage, tip, tip);
            ViewerTestHost.Drag(window, control.PageImage, box, box);
            var editor = MarkupTests.Editor(control);
            Assert.Equal(string.Empty, editor.Text);
            var placed = Assert.Single(control.CalloutsOn(1));
            Assert.False(
                MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(placed.Start.X), Round(placed.Start.Y))),
                "box handle stayed during edit");
            MarkupArrowTests.AssertClear(control, new Point(placed.Start.X + 6, placed.Start.Y));

            editor.Text = "Hi";
            editor.SelectionStart = 2;
            editor.SelectionLength = 0;
            ViewerTestHost.RaiseKey(control, Key.LeftShift);
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.Equal("Hi" + Environment.NewLine, MarkupTests.Editor(control).Text);
            ViewerTestHost.RaiseKeyUp(control, Key.LeftShift);
            MarkupTests.Editor(control).Text = "Hi" + Environment.NewLine + "Yo";
            ViewerTestHost.RaiseKey(control, Key.Enter);

            var callout = Assert.Single(control.CalloutsOn(1));
            Assert.Equal("Hi" + Environment.NewLine + "Yo", callout.Text);
            Assert.Empty(control.TextMarkupsOn(1));
            Assert.Equal(CalloutLayout.BoxSize.Width, callout.End.X - callout.Start.X, 0);
            Assert.Equal(CalloutLayout.BoxSize.Height, callout.End.Y - callout.Start.Y, 0);
            MarkupEditTests.AssertNear(callout.Start, box);
            MarkupEditTests.AssertNear(callout.Leaders[0], tip);
            Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(callout.Start.X), Round(callout.Start.Y))));
            MarkupArrowTests.AssertRed(control, new Point(callout.Start.X + 6, callout.Start.Y));
            MarkupArrowTests.AssertRed(control, Head(callout, 0));

            ViewerTestHost.Drag(window, control.PageImage, new Point(callout.Start.X + 12, callout.Start.Y + 12), new Point(callout.Start.X + 12, callout.Start.Y + 12));
            editor = MarkupTests.Editor(control);
            Assert.Equal(callout.Text, editor.Text);
            editor.Text = "Nope";
            ViewerTestHost.RaiseKey(control, Key.Escape);
            callout = Assert.Single(control.CalloutsOn(1));
            Assert.Equal("Hi" + Environment.NewLine + "Yo", callout.Text);

            control.BeginCallout();
            ViewerTestHost.Drag(window, control.PageImage, new Point(80, 80), new Point(80, 80));
            ViewerTestHost.Drag(window, control.PageImage, new Point(8, 50), new Point(8, 50));
            Assert.Equal(2, control.CalloutsOn(1).Count);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.Single(control.CalloutsOn(1));
            Assert.Equal(0, EditorCount(control));

            control.BeginCallout();
            ViewerTestHost.Drag(window, control.PageImage, tip, tip);
            ViewerTestHost.Drag(window, control.PageImage, new Point(box.X + 20, box.Y + 20), new Point(box.X + 20, box.Y + 20));
            MarkupTests.Editor(control).Text = "Away";
            ViewerTestHost.Drag(window, control.PageImage, new Point(80, 88), new Point(80, 88));
            ViewerTestHost.RaiseKey(control, Key.Escape);
            var kept = control.CalloutsOn(1);
            Assert.Contains(kept, item => item.Text == "Away");
            Assert.Contains(kept, item => item.Text == "Hi" + Environment.NewLine + "Yo");
        }, null, 640, 640);
    }

    [Fact]
    public void Right_click_adds_a_leader_and_the_mark_deletes_it()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            var tip = new Point(72, 60);
            var box = new Point(8, 8);
            var extra = new Point(16, 78);
            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupProperties.HeadSize = 12;
            ViewerTestHost.Drag(window, control.PageImage, tip, tip);
            ViewerTestHost.Drag(window, control.PageImage, box, box);
            MarkupTests.CommitText(control, "Note");

            ViewerTestHost.RightClick(window, control.PageImage, extra);
            var callout = Assert.Single(control.CalloutsOn(1));
            Assert.Equal(2, callout.Leaders.Count);
            MarkupEditTests.AssertNear(callout.Leaders[0], tip);
            MarkupEditTests.AssertNear(callout.Leaders[1], extra);
            AssertAttached(callout);
            var mark = CalloutLayout.DeletePoint(callout, 1);
            Assert.True(
                MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(mark.X + 2), Round(mark.Y))),
                "delete mark");

            ViewerTestHost.Drag(window, control.PageImage, mark, mark);
            callout = Assert.Single(control.CalloutsOn(1));
            Assert.Single(callout.Leaders);
            MarkupEditTests.AssertNear(callout.Leaders[0], tip);

            ViewerTestHost.Drag(window, control.PageImage, CalloutLayout.DeletePoint(callout, 0), CalloutLayout.DeletePoint(callout, 0));
            Assert.Empty(control.CalloutsOn(1));
            Assert.Empty(control.SelectedCallouts);
        }, null, 640, 640);
    }

    [Fact]
    public void Moving_the_box_keeps_arrow_tips_fixed()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            var tip = new Point(76, 58);
            var extra = new Point(8, 80);
            var box = new Point(10, 8);
            control.BeginCallout();
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.MarkupProperties.HeadSize = 12;
            ViewerTestHost.Drag(window, control.PageImage, tip, tip);
            ViewerTestHost.Drag(window, control.PageImage, box, box);
            MarkupTests.CommitText(control, "Go");
            ViewerTestHost.RightClick(window, control.PageImage, extra);
            ViewerTestHost.RaiseKey(control, Key.Escape);
            PdfViewerControlTests.Click(control.SelectButton);
            Assert.False(control.MarkupTool.IsActive);

            var origin = new Point(box.X + 16, box.Y + 12);
            ViewerTestHost.Drag(window, control.PageImage, origin, origin);
            Assert.Single(control.SelectedCallouts);
            var delta = new Vector(6, 8);
            ViewerTestHost.Drag(window, control.PageImage, origin, origin + delta);

            var moved = Assert.Single(control.CalloutsOn(1));
            MarkupEditTests.AssertNear(moved.Start, new Point(box.X + delta.X, box.Y + delta.Y));
            MarkupEditTests.AssertNear(moved.End, new Point(box.X + delta.X + CalloutLayout.BoxSize.Width, box.Y + delta.Y + CalloutLayout.BoxSize.Height));
            MarkupEditTests.AssertNear(moved.Leaders[0], tip);
            MarkupEditTests.AssertNear(moved.Leaders[1], extra);
            AssertAttached(moved);

            var corner = moved.End;
            ViewerTestHost.Drag(window, control.PageImage, corner, new Point(corner.X + 8, corner.Y + 6));
            var resized = Assert.Single(control.CalloutsOn(1));
            MarkupEditTests.AssertNear(resized.Start, moved.Start);
            MarkupEditTests.AssertNear(resized.End, new Point(corner.X + 8, corner.Y + 6));
            MarkupEditTests.AssertNear(resized.Leaders[0], tip);
            MarkupEditTests.AssertNear(resized.Leaders[1], extra);
            AssertAttached(resized);
            AssertDeleteMark(control, resized, 0);
            AssertDeleteMark(control, resized, 1);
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
                ViewerTestHost.Drag(window, control.PageImage, new Point(70, 60), new Point(70, 60));
                ViewerTestHost.Drag(window, control.PageImage, new Point(8, 8), new Point(8, 8));
                ViewerTestHost.RaiseKey(control, Key.Enter);
                ViewerTestHost.Drag(window, control.PageImage, new Point(78, 40), new Point(78, 40));
                ViewerTestHost.Drag(window, control.PageImage, new Point(8, 48), new Point(8, 48));
                ViewerTestHost.RaiseKey(control, Key.Enter);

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
                ViewerTestHost.Drag(window, control.PageImage, new Point(edited[1].Start.X + 10, edited[1].Start.Y + 10), new Point(edited[1].Start.X + 10, edited[1].Start.Y + 10));
                var selected = Assert.Single(control.SelectedCallouts);
                Assert.Equal(Colors.Blue, selected.Color);
                Assert.Equal(Visibility.Visible, bar.Body.Visibility);
                Assert.Equal(Visibility.Collapsed, bar.StopButton.Visibility);
                Assert.Equal(Visibility.Visible, bar.FontProperties.Visibility);
                Assert.Equal(Visibility.Visible, bar.ArrowProperties.Visibility);
                Assert.Equal(20, control.MarkupProperties.FontSize);
                Assert.Equal(ArrowHead.Open, control.MarkupProperties.Head);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(selected.Start.X), Round(selected.Start.Y))));
                var mark = CalloutLayout.DeletePoint(selected, 0);
                Assert.True(MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(mark.X + 2), Round(mark.Y))));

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
                        ViewerTestHost.Drag(host, next.PageImage, new Point(70, 60), new Point(70, 60));
                        ViewerTestHost.Drag(host, next.PageImage, new Point(8, 8), new Point(8, 8));
                        ViewerTestHost.RaiseKey(next, Key.Enter);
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

    private static CalloutMarkup Expected(PdfViewerControl control, int page, Point box, Point tip)
    {
        var placed = CalloutLayout.BoxAt(box, new Size(10000, 10000));
        return new CalloutMarkup(
            page,
            placed.TopLeft,
            placed.BottomRight,
            string.Empty,
            control.MarkupFontSize,
            control.MarkupColor,
            control.MarkupThickness,
            control.MarkupOpacity,
            control.MarkupProperties.Ends,
            control.MarkupProperties.Head,
            control.MarkupProperties.HeadSize,
            control.MarkupProperties.Style,
            new[] { tip });
    }

    private static void AssertDeleteMark(PdfViewerControl control, CalloutMarkup callout, int leader)
    {
        var mark = CalloutLayout.DeletePoint(callout, leader);
        Assert.True(
            MarkupEditTests.IsHandle(ViewerTestHost.Pixel(control.MarkupLayer, Round(mark.X + 2), Round(mark.Y))),
            $"delete mark {leader}");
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

    private static int EditorCount(PdfViewerControl control)
    {
        var count = 0;
        foreach (var slot in control.PageHost.Children.OfType<PageSlot>())
        {
            foreach (var child in slot.Children)
            {
                if (child is TextBox)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int Round(double value)
    {
        return (int)Math.Round(value);
    }
}
