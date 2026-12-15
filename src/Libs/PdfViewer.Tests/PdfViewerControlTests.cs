using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfViewerControlTests
{
    [Fact]
    public void Load_sets_page_count_current_page_zoom_and_bitmap()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            Assert.Equal(2, control.PageCount);
            Assert.Equal(1, control.CurrentPage);
            Assert.Equal(1d, control.Zoom);
            var bitmap = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
            Assert.Equal(SamplePixels, bitmap.PixelWidth);
            Assert.Equal(SamplePixels, bitmap.PixelHeight);
        });
    }

    [Fact]
    public void CurrentPage_accepts_second_page_and_rejects_out_of_range()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            control.CurrentPage = 2;
            Assert.Equal(2, control.CurrentPage);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CurrentPage = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CurrentPage = 3);
        });
    }

    [Fact]
    public void Zoom_scales_the_page_and_rejects_out_of_range()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(ViewerTestHost.SamplePath);
            var bitmap = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
            control.Zoom = 2;
            Assert.Equal(2d, control.Zoom);
            Assert.Same(bitmap, control.PageImage.Source);
            Assert.Equal(SamplePixels, bitmap.PixelWidth);
            Assert.Equal(SamplePixels, bitmap.PixelHeight);
            var scale = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
            Assert.Equal(2d, scale.ScaleX);
            Assert.Equal(2d, scale.ScaleY);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = 4.1);
        });
    }

    [Fact]
    public void Wheel_zoom_keeps_the_prerendered_bitmap()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var first = control.PageImage.Source;
                for (var notch = 0; notch < 5; notch++)
                {
                    ViewerTestHost.RaiseWheel(control, 120);
                }

                Assert.True(control.Zoom <= PageImageScale.RenderZoom);
                Assert.Same(first, control.PageImage.Source);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(first, control.PageImage.Source);

                control.Zoom = 1;
                control.CurrentPage = 2;
                var second = control.PageImage.Source;
                var page = Assert.IsAssignableFrom<BitmapSource>(second);
                Assert.NotSame(first, second);
                Assert.Equal(SamplePixels, page.PixelWidth);
                Assert.Equal(SamplePixels, page.PixelHeight);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(second, control.PageImage.Source);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Wheel_zoom_past_the_prerender_renders_once_after_settle()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var first = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
                var notches = 0;
                while (control.Zoom <= PageImageScale.RenderZoom)
                {
                    ViewerTestHost.RaiseWheel(control, 120);
                    notches++;
                    Assert.True(notches < 40);
                }

                Assert.Same(first, control.PageImage.Source);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var sharp = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
                Assert.NotSame(first, sharp);
                Assert.True(sharp.PixelWidth > first.PixelWidth);
                Assert.True(sharp.PixelHeight > first.PixelHeight);

                ViewerTestHost.RaiseWheel(control, -120);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(sharp, control.PageImage.Source);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Mouse_wheel_zooms_and_clamps()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                ViewerTestHost.RaiseWheel(control, 120);
                Assert.Equal(1.1, control.Zoom);
                control.Zoom = 4;
                ViewerTestHost.RaiseWheel(control, 120);
                Assert.Equal(4d, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Drag_right_decreases_horizontal_offset()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl { Width = 120, Height = 120 };
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                control.Zoom = 4;
                window = ViewerTestHost.Show(control);
                control.Viewport.ScrollToHorizontalOffset(80);
                control.UpdateLayout();
                var start = control.Viewport.HorizontalOffset;
                Assert.True(
                    control.Viewport.ScrollableWidth > 50 && start > 40,
                    $"scrollable={control.Viewport.ScrollableWidth} start={start} extent={control.Viewport.ExtentWidth} viewport={control.Viewport.ViewportWidth}");

                ViewerTestHost.GetCursorPos(out var savedCursor);
                try
                {
                    ViewerTestHost.PostPointer(window, control.Viewport, new Point(40, 40), ViewerTestHost.WmLButtonDown, (IntPtr)ViewerTestHost.MkLeft);
                    ViewerTestHost.PostPointer(window, control.Viewport, new Point(110, 40), ViewerTestHost.WmMouseMove, (IntPtr)ViewerTestHost.MkLeft);
                    var offset = control.Viewport.HorizontalOffset;
                    ViewerTestHost.PostPointer(window, control.Viewport, new Point(110, 40), ViewerTestHost.WmLButtonUp, IntPtr.Zero);
                    Assert.True(
                        offset < start,
                        $"start={start} offset={offset} pos={Mouse.GetPosition(control.Viewport)}");
                }
                finally
                {
                    ViewerTestHost.SetCursorPos(savedCursor.X, savedCursor.Y);
                }
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Drag_then_enter_raises_page_rectangle()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.Equal(new Rect(20, 30, 40, 40), Confirm(control));
            Assert.False(control.CropLayer.IsShown);
        });
    }

    [Fact]
    public void East_handle_then_enter_raises_resized_rectangle()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.Drag(window, control.PageImage, new Point(60, 50), new Point(80, 50));
            Assert.Equal(new Rect(20, 30, 60, 40), Confirm(control));
        });
    }

    [Fact]
    public void Move_then_enter_raises_moved_rectangle()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            ViewerTestHost.Drag(window, control.PageImage, new Point(40, 50), new Point(50, 55));
            Assert.Equal(new Rect(30, 35, 40, 40), Confirm(control));
        });
    }

    [Fact]
    public void Escape_removes_rectangle_and_restores_pan()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            window.Width = 120;
            window.Height = 120;
            control.UpdateLayout();
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.True(control.CropLayer.IsShown);

            var raised = false;
            control.CropConfirmed += (_, _) => raised = true;
            ViewerTestHost.RaiseKey(control, Key.Escape);
            Assert.False(raised);
            Assert.False(control.CropLayer.IsShown);

            control.Zoom = 4;
            control.Viewport.ScrollToHorizontalOffset(80);
            control.UpdateLayout();
            var start = control.Viewport.HorizontalOffset;
            ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
            Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
        });
    }

    [Fact]
    public void Zoom_keeps_page_rectangle_until_enter()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            control.Zoom = 2;
            Assert.Equal(new Rect(20, 30, 40, 40), Confirm(control));
        });
    }

    [Fact]
    public void Page_change_drops_rectangle_without_confirming()
    {
        ViewerTestHost.RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            ViewerTestHost.Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.True(control.CropLayer.IsShown);

            var raised = false;
            control.CropConfirmed += (_, _) => raised = true;
            control.CurrentPage = 2;
            ViewerTestHost.RaiseKey(control, Key.Enter);
            Assert.False(raised);
            Assert.False(control.CropLayer.IsShown);
        });
    }

    [Fact]
    public void Closing_the_host_does_not_dispose_the_control()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                window.Close();
                window = null;
                Assert.Equal(2, control.PageCount);
                control.CurrentPage = 2;
                Assert.Equal(2, control.CurrentPage);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Disposed_page_menu_click_does_not_throw()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                var item = Assert.IsType<MenuItem>(control.Viewport.ContextMenu.Items[0]);
                control.Dispose();
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            }
            finally
            {
                control.Dispose();
            }
        });
    }

    private static Rect Confirm(PdfViewerControl control)
    {
        Rect? confirmed = null;
        control.CropConfirmed += (_, rect) => confirmed = rect;
        ViewerTestHost.RaiseKey(control, Key.Enter);
        return Assert.IsType<Rect>(confirmed);
    }

    private static int SamplePixels => (int)Math.Ceiling(PdfLibrary.DipPerInch * PageImageScale.RenderZoom);
}
