using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupTests
{
    [Fact]
    public void Drag_creates_a_line_with_the_current_color_and_thickness()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));

            var line = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(MarkupKind.Line, line.Kind);
            AssertNear(line.Start, new Point(20, 30));
            AssertNear(line.End, new Point(60, 70));
            Assert.Equal(Colors.Red, line.Color);
            Assert.Equal(2d, line.Thickness);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Drag_creates_a_rectangle_and_keeps_the_earlier_stroke()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.MarkupColor = Colors.Red;
            control.MarkupThickness = 2;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));

            control.MarkupColor = Colors.Blue;
            control.MarkupThickness = 4;
            control.BeginRectangle();
            ViewerTestHost.Drag(window, control.PageImage, new Point(10, 15), new Point(40, 55));

            var markups = control.MarkupsOn(1);
            Assert.Equal(2, markups.Count);
            Assert.Equal(Colors.Red, markups[0].Color);
            Assert.Equal(2d, markups[0].Thickness);
            Assert.Equal(MarkupKind.Rectangle, markups[1].Kind);
            AssertNear(markups[1].Start, new Point(10, 15));
            AssertNear(markups[1].End, new Point(40, 55));
            Assert.Equal(Colors.Blue, markups[1].Color);
            Assert.Equal(4d, markups[1].Thickness);
        });
    }

    [Fact]
    public void Thickness_rejects_zero_and_negative()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupThickness = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.MarkupThickness = -1);
        });
    }

    [Fact]
    public void Page_change_keeps_markups_on_their_page()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            var created = Assert.Single(control.MarkupsOn(1));

            control.CurrentPage = 2;
            Assert.Empty(control.MarkupsOn(2));
            Assert.False(control.MarkupLayer.IsShown);

            control.CurrentPage = 1;
            var kept = Assert.Single(control.MarkupsOn(1));
            Assert.Equal(created.Start, kept.Start);
            Assert.Equal(created.End, kept.End);
            Assert.Equal(created.Color, kept.Color);
            Assert.Equal(created.Thickness, kept.Thickness);
            Assert.True(control.MarkupLayer.IsShown);
        });
    }

    [Fact]
    public void Escape_keeps_the_markup_and_restores_pan()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            window.Width = 120;
            window.Height = 120;
            control.UpdateLayout();
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            Assert.Single(control.MarkupsOn(1));
            control.Zoom = 4;
            control.Viewport.ScrollToHorizontalOffset(80);
            control.UpdateLayout();
            var start = control.Viewport.HorizontalOffset;
            ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
            Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
        });
    }

    [Fact]
    public void Escape_then_crop_still_confirms()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginLine();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.RaiseKey(control, Key.Escape);

            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Rect? confirmed = null;
            control.CropConfirmed += (_, rect) => confirmed = rect;
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.True(confirmed is Rect rect && rect.Width > 1 && rect.Height > 1);
            Assert.Single(control.MarkupsOn(1));
        });
    }

    private static void AssertNear(Point actual, Point expected)
    {
        Assert.True(
            Math.Abs(actual.X - expected.X) < 1 && Math.Abs(actual.Y - expected.Y) < 1,
            $"expected {expected} actual {actual}");
    }
}
