using System.Windows;
using System.Windows.Media;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupZoomTests
{
    [Fact]
    public void Zoom_out_below_page_extents_keeps_the_markup_on_its_page_point()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            DrawLine(window, control);
            control.Zoom = 0.25;
            control.UpdateLayout();

            var origin = control.PageImage.TranslatePoint(new Point(0, 0), control.PageHost);
            Assert.True(origin.X > 1 && origin.Y > 1, $"page origin {origin} is not inside the letterbox");
            AssertSamePagePoint(control, new Point(48, 48));
            AssertRed(Ink(control, new Point(48, 48)));
        }, null, 640, 640);
    }

    [Fact]
    public void Zoom_in_keeps_the_markup_on_its_page_point()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            DrawLine(window, control);
            control.Zoom = 4;
            control.UpdateLayout();

            var origin = control.PageImage.TranslatePoint(new Point(0, 0), control.PageHost);
            MarkupEditTests.AssertNear(origin, new Point(0, 0));
            Assert.True(control.PageImage.DesiredSize.Width > control.Viewport.ViewportWidth);
            AssertSamePagePoint(control, new Point(48, 48));
            AssertRed(Ink(control, new Point(48, 48)));
        }, null, 240, 240);
    }

    [Fact]
    public void Selection_and_handles_stay_on_the_page_after_zoom()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            DrawLine(window, control);
            ViewerTestHost.Drag(window, control.PageImage, new Point(48, 48), new Point(48, 48));
            Assert.Single(control.SelectedMarkups);

            control.Zoom = 0.25;
            control.UpdateLayout();
            AssertHandle(control, new Point(24, 48));
            AssertHandle(control, new Point(72, 48));

            ViewerTestHost.Drag(window, control.PageImage, new Point(24, 48), new Point(24, 60));
            var resized = Assert.Single(control.MarkupsOn(1));
            MarkupEditTests.AssertNear(resized.Start, new Point(24, 60));
            MarkupEditTests.AssertNear(resized.End, new Point(72, 48));
            AssertHandle(control, new Point(24, 60));

            control.Zoom = 4;
            control.UpdateLayout();
            AssertHandle(control, new Point(24, 60));
            AssertHandle(control, new Point(72, 48));
            AssertSamePagePoint(control, new Point(48, 48));
        }, null, 640, 640);
    }

    private static void DrawLine(Window window, PdfViewerControl control)
    {
        control.BeginLine();
        control.MarkupColor = Colors.Red;
        control.MarkupThickness = 24;
        control.MarkupOpacity = PdfMarkup.MaximumOpacity;
        ViewerTestHost.Drag(window, control.PageImage, new Point(24, 48), new Point(72, 48));
        var line = Assert.Single(control.MarkupsOn(1));
        MarkupEditTests.AssertNear(line.Start, new Point(24, 48));
        MarkupEditTests.AssertNear(line.End, new Point(72, 48));
    }

    private static void AssertSamePagePoint(PdfViewerControl control, Point pagePoint)
    {
        control.UpdateLayout();
        var onPage = control.PageImage.TranslatePoint(pagePoint, control.PageHost);
        var onMarkup = control.MarkupLayer.TranslatePoint(pagePoint, control.PageHost);
        MarkupEditTests.AssertNear(onMarkup, onPage);
    }

    private static void AssertHandle(PdfViewerControl control, Point pagePoint)
    {
        AssertSamePagePoint(control, pagePoint);
        Assert.True(MarkupEditTests.IsHandle(Ink(control, pagePoint)), $"handle at {pagePoint}");
    }

    private static Color Ink(PdfViewerControl control, Point pagePoint)
    {
        control.UpdateLayout();
        var at = control.PageImage.TranslatePoint(pagePoint, control.PageHost);
        return ViewerTestHost.Pixel(control.PageHost, (int)Math.Round(at.X), (int)Math.Round(at.Y));
    }

    private static void AssertRed(Color color)
    {
        Assert.True(color.R > 180 && color.G < 40 && color.B < 40, $"color={color}");
    }
}
