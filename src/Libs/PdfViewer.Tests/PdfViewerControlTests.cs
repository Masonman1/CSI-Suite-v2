using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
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
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control, 240, 90);
                Assert.Equal(2, control.PageCount);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(1d, control.Zoom);
                var page = control.PageImage.Source;
                Assert.NotNull(page);
                Assert.Equal(96d, page.Width);
                Assert.Equal(96d, page.Height);
                Assert.Single(Drawings(page));
                var bitmap = BaseBitmap(page);
                Assert.Equal(Pixels(page.Width, PageImageScale.FirstZoom), bitmap.PixelWidth);
                Assert.Equal(Pixels(page.Height, PageImageScale.FirstZoom), bitmap.PixelHeight);
                Assert.Equal(PageImageScale.FirstDpi, bitmap.DpiX);
                Assert.Equal(PageImageScale.FirstDpi, bitmap.DpiY);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Zoom_replaces_pixels_without_changing_page_layout()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var page = control.PageImage.Source;
                Assert.NotNull(page);
                var width = page.Width;
                var height = page.Height;
                Assert.Equal(Transform.Identity, control.PageImage.LayoutTransform);
                var first = ClipBitmap(page);

                control.Zoom = 2;
                Assert.Same(first, ClipBitmap(control.PageImage.Source));
                var scale = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(2d, scale.ScaleX);
                Assert.Equal(2d, scale.ScaleY);

                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, page));
                var sharpSource = control.PageImage.Source;
                Assert.Equal(2, Drawings(sharpSource).Count);
                Assert.Same(first, BaseBitmap(sharpSource));
                var sharp = ClipBitmap(sharpSource);
                Assert.NotSame(first, sharp);
                var visible = VisiblePage(control);
                var target = Math.Min(control.Zoom, PageImageScale.RenderZoom);
                Assert.Equal(Pixels(visible.Width, target), sharp.PixelWidth);
                Assert.Equal(Pixels(visible.Height, target), sharp.PixelHeight);
                Assert.Equal(width, sharpSource.Width);
                Assert.Equal(height, sharpSource.Height);
                var after = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(scale.ScaleX, after.ScaleX);
                Assert.Equal(scale.ScaleY, after.ScaleY);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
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
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var bitmap = ClipBitmap(control.PageImage.Source);
                control.Zoom = 2;
                Assert.Equal(2d, control.Zoom);
                Assert.Same(bitmap, ClipBitmap(control.PageImage.Source));
                var scale = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(2d, scale.ScaleX);
                Assert.Equal(2d, scale.ScaleY);
                Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = 0);
                Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = PdfViewerControl.MaxZoom + 0.1);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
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
                var detail = control.PageImage.Source;
                ViewerTestHost.RaiseWheel(control, 120);
                Assert.Equal(1.1, control.Zoom);
                Assert.True(control.Zoom <= PageImageScale.FirstZoom);
                Assert.Same(detail, control.PageImage.Source);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(detail, control.PageImage.Source);

                control.Zoom = 1;
                var before = control.PageImage.Source;
                control.CurrentPage = 2;
                Assert.Equal(2, control.CurrentPage);
                Assert.Same(before, control.PageImage.Source);
                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, before));
                var page = BaseBitmap(control.PageImage.Source);
                Assert.Equal(Pixels(control.PageImage.Source.Width, PageImageScale.FirstZoom), page.PixelWidth);
                Assert.Equal(Pixels(control.PageImage.Source.Height, PageImageScale.FirstZoom), page.PixelHeight);
                Assert.Equal(PageImageScale.FirstDpi, page.DpiX);
                Assert.Equal(PageImageScale.FirstDpi, page.DpiY);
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
                var first = control.PageImage.Source;
                Assert.NotNull(first);
                var notches = 0;
                while (control.Zoom <= PageImageScale.FirstZoom)
                {
                    ViewerTestHost.RaiseWheel(control, 120);
                    notches++;
                    Assert.True(notches < 40);
                }

                Assert.Same(first, control.PageImage.Source);
                var width = first.Width;
                var height = first.Height;
                var scale = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, first));
                var sharpSource = control.PageImage.Source;
                Assert.NotSame(first, sharpSource);
                Assert.Same(BaseBitmap(first), BaseBitmap(sharpSource));
                var visible = VisiblePage(control);
                var target = Math.Min(control.Zoom, PageImageScale.RenderZoom);
                var sharp = ClipBitmap(sharpSource);
                Assert.Equal(Pixels(visible.Width, target), sharp.PixelWidth);
                Assert.Equal(Pixels(visible.Height, target), sharp.PixelHeight);
                Assert.Equal(width, sharpSource.Width);
                Assert.Equal(height, sharpSource.Height);
                var after = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(scale.ScaleX, after.ScaleX);
                Assert.Equal(scale.ScaleY, after.ScaleY);

                ViewerTestHost.RaiseWheel(control, -120);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(sharpSource, control.PageImage.Source);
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
                control.Zoom = PdfViewerControl.MaxZoom;
                ViewerTestHost.RaiseWheel(control, 120);
                Assert.Equal(PdfViewerControl.MaxZoom, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Zoom_past_the_previous_maximum_is_allowed()
    {
        const double previousMaximum = 4;
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Assert.Equal(PdfViewerControl.MaxZoom, PageImageScale.RenderZoom);
                Assert.True(PdfViewerControl.MaxZoom >= previousMaximum * 2);
                control.Zoom = previousMaximum;
                ViewerTestHost.RaiseWheel(control, 120);
                Assert.True(control.Zoom > previousMaximum);
                control.Zoom = PdfViewerControl.MaxZoom;
                Assert.Equal(PdfViewerControl.MaxZoom, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Settled_zoom_and_pan_render_the_visible_region_at_the_higher_dpi()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control, 220, 220);
                var first = control.PageImage.Source;
                Assert.NotNull(first);
                control.Zoom = PdfViewerControl.MaxZoom;
                var live = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(PdfViewerControl.MaxZoom, live.ScaleX);
                Assert.Equal(PdfViewerControl.MaxZoom, live.ScaleY);
                Assert.Same(first, control.PageImage.Source);

                ViewerTestHost.Until(() => Drawings(control.PageImage.Source).Count == 2);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var settled = control.PageImage.Source;
                AssertSameClip(control, first, settled);

                control.Viewport.ScrollToHorizontalOffset(control.Viewport.HorizontalOffset + 1);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(settled, control.PageImage.Source);

                Assert.True(control.Viewport.ScrollableWidth > 160, $"scrollable={control.Viewport.ScrollableWidth}");
                control.Viewport.ScrollToHorizontalOffset(160);
                Assert.Same(settled, control.PageImage.Source);
                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, settled));
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                AssertSameClip(control, first, control.PageImage.Source);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Settled_raster_is_at_the_capped_dpi()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.Zoom = 2;
                var live = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(2d, live.ScaleX);
                Assert.Equal(2d, live.ScaleY);
                Assert.Single(Drawings(control.PageImage.Source));
                ViewerTestHost.Until(() => Drawings(control.PageImage.Source).Count == 2);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var source = control.PageImage.Source;
                var capped = CapPixelsPerPoint.Zoom(control.Zoom, source.Width, source.Height);
                var visible = VisiblePage(control);
                var sharp = ClipBitmap(source);
                Assert.Equal(Pixels(visible.Width, capped), sharp.PixelWidth);
                Assert.Equal(Pixels(visible.Height, capped), sharp.PixelHeight);
                Assert.True(sharp.DpiX > PageImageScale.FirstDpi, $"dpiX={sharp.DpiX}");
                Assert.Equal(2d, Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform).ScaleX);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Settled_large_page_raster_stays_inside_the_pixel_budget()
    {
        ViewerTestHost.RunSta(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
            File.WriteAllBytes(path, PagePdf(600, 600));
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(path);
                window = ViewerTestHost.Show(control, 240, 240);
                var page = control.PageImage.Source;
                Assert.NotNull(page);
                control.Zoom = 4;
                var live = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                Assert.Equal(4d, live.ScaleX);
                Assert.Same(page, control.PageImage.Source);
                ViewerTestHost.Until(() => Drawings(control.PageImage.Source).Count == 2, 10000);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var source = control.PageImage.Source;
                var capped = CapPixelsPerPoint.Zoom(control.Zoom, source.Width, source.Height);
                var edge = Math.Max(source.Width, source.Height) * capped;
                Assert.True(capped < control.Zoom, $"capped={capped} zoom={control.Zoom}");
                Assert.True(edge <= CapPixelsPerPoint.MaxEdge, $"edge={edge}");
                Assert.True(edge * edge <= CapPixelsPerPoint.MaxPixels + 1d, $"pixels={edge * edge}");
                var visible = VisiblePage(control);
                var sharp = ClipBitmap(source);
                Assert.Equal(Pixels(visible.Width, capped), sharp.PixelWidth);
                Assert.Equal(Pixels(visible.Height, capped), sharp.PixelHeight);
                Assert.True(sharp.DpiX < control.Zoom * PdfUnits.DipPerInch, $"dpiX={sharp.DpiX}");
                Assert.Equal(4d, Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform).ScaleX);
            }
            finally
            {
                window?.Close();
                control.Dispose();
                File.Delete(path);
            }
        });
    }

    [Fact]
    public void Wheel_ticks_scale_the_raster_until_one_settle_render()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.Zoom = 2;
                ViewerTestHost.Until(() => Drawings(control.PageImage.Source).Count == 2);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var settled = control.PageImage.Source;
                for (var tick = 0; tick < 5; tick++)
                {
                    ViewerTestHost.RaiseWheel(control, 120);
                    Assert.Same(settled, control.PageImage.Source);
                    var scale = Assert.IsType<ScaleTransform>(control.PageImage.LayoutTransform);
                    Assert.Equal(control.Zoom, scale.ScaleX);
                    Assert.Equal(control.Zoom, scale.ScaleY);
                }

                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, settled));
                var sharp = control.PageImage.Source;
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Same(sharp, control.PageImage.Source);
                Assert.Equal(2, Drawings(sharp).Count);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Returning_to_a_zoom_reuses_the_cached_raster()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.Zoom = 2;
                ViewerTestHost.Until(() => Drawings(control.PageImage.Source).Count == 2);
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var first = ClipBitmap(control.PageImage.Source);
                var capped = CapPixelsPerPoint.Zoom(control.Zoom, control.PageImage.Source.Width, control.PageImage.Source.Height);
                var visible = VisiblePage(control);
                Assert.Equal(Pixels(visible.Width, capped), first.PixelWidth);
                Assert.Equal(Pixels(visible.Height, capped), first.PixelHeight);
                control.Zoom = 4;
                ViewerTestHost.Until(() => !ReferenceEquals(ClipBitmap(control.PageImage.Source), first));
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                var closer = control.PageImage.Source;
                control.Zoom = 2;
                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, closer));
                ViewerTestHost.Wait(PageImageScale.SettleInterval + TimeSpan.FromMilliseconds(100));
                Assert.Equal(2d, control.Zoom);
                Assert.Same(first, ClipBitmap(control.PageImage.Source));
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

    [Fact]
    public void Rapid_page_change_drops_the_previous_detail_render()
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
                control.Zoom = 2;
                control.CurrentPage = 2;
                Assert.Equal(2, control.CurrentPage);
                Assert.Same(first, control.PageImage.Source);
                control.Zoom = 1;
                ViewerTestHost.Until(() => !ReferenceEquals(control.PageImage.Source, first));
                var second = control.PageImage.Source;
                Assert.Single(Drawings(second));
                var bitmap = BaseBitmap(second);
                Assert.Equal(Pixels(second.Width, PageImageScale.FirstZoom), bitmap.PixelWidth);
                Assert.Equal(Pixels(second.Height, PageImageScale.FirstZoom), bitmap.PixelHeight);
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
    public void Page_buttons_move_the_primary_page_and_stop_at_the_ends()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Assert.Equal(1, control.CurrentPage);
                Click(control.NextPageButton);
                Assert.Equal(2, control.CurrentPage);
                Click(control.NextPageButton);
                Assert.Equal(2, control.CurrentPage);
                Click(control.PreviousPageButton);
                Assert.Equal(1, control.CurrentPage);
                Click(control.PreviousPageButton);
                Assert.Equal(1, control.CurrentPage);
                Click(control.LastPageButton);
                Assert.Equal(2, control.CurrentPage);
                Click(control.FirstPageButton);
                Assert.Equal(1, control.CurrentPage);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Split_vertical_keeps_an_independent_secondary_page()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var primary = control.PageImage.Source;
                Click(control.SplitVerticalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal(Visibility.Visible, control.SecondaryViewport.Visibility);
                Assert.Equal(1, control.SecondaryPage);
                Assert.Equal(1, control.CurrentPage);

                Activate(control.SecondaryViewport);
                Click(control.NextPageButton);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2, control.SecondaryPage);
                Assert.Same(primary, control.PageImage.Source);

                Click(control.UnsplitButton);
                Assert.Equal(Visibility.Collapsed, control.SecondaryViewport.Visibility);
                Assert.Equal(1, control.CurrentPage);

                Click(control.SplitHorizontalButton);
                Assert.Equal(Visibility.Visible, control.SecondaryViewport.Visibility);
                Assert.Equal(1, control.CurrentPage);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Split_resize_keeps_each_page_at_its_zoom()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.Zoom = 2;
                Click(control.SplitVerticalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal(GridResizeBehavior.PreviousAndNext, control.SplitBar.ResizeBehavior);
                var verticalPrimary = PageSize(control.PageImage);
                var verticalSecondary = PageSize(control.SecondaryPageImage);
                var verticalPrimaryOffset = Offset(control.Viewport);
                var verticalSecondaryOffset = Offset(control.SecondaryViewport);

                control.ViewSplit.ColumnDefinitions[0].Width = new GridLength(80);
                control.UpdateLayout();
                AssertHeld(control.PageImage, control.Zoom, verticalPrimary);
                AssertHeld(control.SecondaryPageImage, control.Zoom, verticalSecondary);
                Assert.Equal(verticalPrimaryOffset, Offset(control.Viewport));
                Assert.Equal(verticalSecondaryOffset, Offset(control.SecondaryViewport));

                Click(control.UnsplitButton);
                Click(control.SplitHorizontalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal(GridResizeBehavior.PreviousAndNext, control.SplitBar.ResizeBehavior);
                var horizontalPrimary = PageSize(control.PageImage);
                var horizontalSecondary = PageSize(control.SecondaryPageImage);
                var horizontalPrimaryOffset = Offset(control.Viewport);
                var horizontalSecondaryOffset = Offset(control.SecondaryViewport);

                control.ViewSplit.RowDefinitions[0].Height = new GridLength(40);
                control.UpdateLayout();
                AssertHeld(control.PageImage, control.Zoom, horizontalPrimary);
                AssertHeld(control.SecondaryPageImage, control.Zoom, horizontalSecondary);
                Assert.Equal(horizontalPrimaryOffset, Offset(control.Viewport));
                Assert.Equal(horizontalSecondaryOffset, Offset(control.SecondaryViewport));
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Pane_tab_shows_the_page_name_and_activates_that_pane()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Assert.Equal("Page 1", control.PrimaryTab.Content);
                Assert.Equal(Visibility.Visible, control.PrimaryTab.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SecondaryPane.Visibility);

                Click(control.SplitVerticalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal("Page 1", control.PrimaryTab.Content);
                Assert.Equal("Page 1", control.SecondaryTab.Content);
                Assert.True(control.SecondaryTab.IsVisible);

                Click(control.SecondaryTab);
                Click(control.NextPageButton);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2, control.SecondaryPage);
                Assert.Equal("Page 1", control.PrimaryTab.Content);
                Assert.Equal("Page 2", control.SecondaryTab.Content);

                Click(control.UnsplitButton);
                Assert.Equal(Visibility.Collapsed, control.SecondaryPane.Visibility);
                Assert.False(control.SecondaryTab.IsVisible);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Bookmark_selection_navigates_the_active_pane_and_either_close_unsplits()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.AddBookmark(null, "One", 1);
                control.AddBookmark(null, "Two", 2);
                control.Zoom = 2;
                Assert.Equal(Visibility.Collapsed, control.PrimaryClose.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SecondaryClose.Visibility);

                Click(control.SplitVerticalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal(Visibility.Visible, control.PrimaryClose.Visibility);
                Assert.Equal(Visibility.Visible, control.SecondaryClose.Visibility);

                Click(control.SecondaryTab);
                SelectBookmark(control, 1);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2, control.SecondaryPage);
                Assert.Equal("One", control.PrimaryTab.Content);
                Assert.Equal("Two", control.SecondaryTab.Content);
                Assert.Equal("Two", BookmarkTitle(control));

                SelectBookmark(control, 0);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(1, control.SecondaryPage);
                Assert.Equal("One", control.SecondaryTab.Content);

                Click(control.PrimaryTab);
                Assert.Equal("One", BookmarkTitle(control));
                SelectBookmark(control, 1);
                Assert.Equal(2, control.CurrentPage);
                Assert.Equal(1, control.SecondaryPage);
                Assert.Equal("Two", control.PrimaryTab.Content);
                Assert.Equal("One", control.SecondaryTab.Content);
                Assert.Equal("Two", BookmarkTitle(control));

                Click(control.SecondaryTab);
                Assert.Equal("One", BookmarkTitle(control));
                Click(control.PrimaryTab);
                Assert.Equal("Two", BookmarkTitle(control));

                var secondaryOffset = Offset(control.SecondaryViewport);
                Click(control.PrimaryClose);
                Assert.Equal(Visibility.Collapsed, control.SecondaryPane.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SplitBar.Visibility);
                Assert.Equal(Visibility.Collapsed, control.PrimaryClose.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SecondaryClose.Visibility);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2d, control.Zoom);
                Assert.Equal("One", control.PrimaryTab.Content);
                Assert.Equal("One", BookmarkTitle(control));
                ViewerTestHost.Until(() => Offset(control.Viewport) == secondaryOffset);

                Click(control.SplitHorizontalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Assert.Equal(Visibility.Visible, control.PrimaryClose.Visibility);
                Assert.Equal(Visibility.Visible, control.SecondaryClose.Visibility);
                Assert.Equal(1, control.CurrentPage);
                Click(control.PrimaryTab);
                SelectBookmark(control, 1);
                Assert.Equal(2, control.CurrentPage);
                Assert.Equal(1, control.SecondaryPage);
                var primaryOffset = Offset(control.Viewport);
                Click(control.SecondaryClose);
                Assert.Equal(Visibility.Collapsed, control.SecondaryViewport.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SplitBar.Visibility);
                Assert.Equal(Visibility.Collapsed, control.PrimaryClose.Visibility);
                Assert.Equal(Visibility.Collapsed, control.SecondaryClose.Visibility);
                Assert.Equal(2, control.CurrentPage);
                Assert.Equal(2d, control.Zoom);
                Assert.Equal("Two", BookmarkTitle(control));
                Assert.Equal(primaryOffset, Offset(control.Viewport));
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void One_full_page_fits_the_primary_page()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var width = control.PageImage.Source.Width;
                var height = control.PageImage.Source.Height;
                var expected = Math.Clamp(
                    Math.Min(control.Viewport.ViewportWidth / width, control.Viewport.ViewportHeight / height),
                    0.25,
                    4);
                Click(control.OneFullPageButton);
                Assert.Equal(expected, control.Zoom, 5);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Scrolling_pages_wheel_moves_the_page_instead_of_zooming()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                var zoom = control.Zoom;
                var offset = control.Viewport.VerticalOffset;
                Click(control.ScrollingPagesButton);
                ViewerTestHost.RaiseWheel(control, -120);
                Assert.Equal(zoom, control.Zoom);
                Assert.True(
                    control.Viewport.VerticalOffset > offset || control.CurrentPage > 1,
                    $"offset={control.Viewport.VerticalOffset} page={control.CurrentPage}");
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Select_stops_pan_until_pan_is_toggled_back_on()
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
                Click(control.SelectButton);
                ViewerTestHost.GetCursorPos(out var savedCursor);
                try
                {
                    ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
                    Assert.Equal(start, control.Viewport.HorizontalOffset);
                    Click(control.PanButton);
                    control.Viewport.ScrollToHorizontalOffset(80);
                    control.UpdateLayout();
                    start = control.Viewport.HorizontalOffset;
                    ViewerTestHost.Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
                    Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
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
    public void Zoom_tool_click_uses_the_wheel_factor()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Click(control.ZoomToolButton);
                var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
                };
                control.Viewport.RaiseEvent(args);
                Assert.Equal(1.1, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Previous_view_restores_page_and_zoom()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                control.Zoom = 2;
                control.CurrentPage = 2;
                Click(control.PreviousViewButton);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2, control.Zoom);
                Click(control.PreviousViewButton);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(1, control.Zoom);
                Click(control.NextViewButton);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal(2, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Scrolling_pages_sets_the_hand_cursor()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Click(control.ScrollingPagesButton);
                Assert.Equal(Cursors.Hand, control.Viewport.Cursor);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Select_drag_produces_a_selection_rectangle()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Click(control.SelectButton);
                ViewerTestHost.GetCursorPos(out var savedCursor);
                try
                {
                    ViewerTestHost.Drag(window, control.Viewport, new Point(20, 20), new Point(70, 60));
                    Assert.True(control.SelectionBand.Width > 0, $"width={control.SelectionBand.Width}");
                    Assert.True(control.SelectionBand.Height > 0, $"height={control.SelectionBand.Height}");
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
    public void Select_text_drag_highlights_text_and_ctrl_c_copies_it()
    {
        ViewerTestHost.RunSta(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
            File.WriteAllBytes(path, HelloPdf());
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(path);
                window = ViewerTestHost.Show(control);
                Click(control.SelectTextButton);
                Assert.Equal(Cursors.IBeam, control.Viewport.Cursor);
                ViewerTestHost.GetCursorPos(out var savedCursor);
                try
                {
                    ViewerTestHost.Drag(window, control.PageImage, new Point(0, 0), new Point(90, 90));
                    Assert.True(control.TextHighlightCount > 0, $"highlights={control.TextHighlightCount}");
                    Clipboard.SetText(string.Empty);
                    ViewerTestHost.RaiseKey(control, Key.LeftCtrl);
                    ViewerTestHost.RaiseKey(control, Key.C);
                    Assert.Contains("Hello", Clipboard.GetText(), StringComparison.Ordinal);
                    Click(control.SelectButton);
                    Assert.Equal(0, control.TextHighlightCount);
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
                File.Delete(path);
            }
        });
    }

    [Fact]
    public void Zoom_tool_pointer_shows_plus_and_ctrl_zooms_out()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Click(control.ZoomToolButton);
                Assert.Same(MagnifierCursor.ZoomIn, control.Viewport.Cursor);
                ViewerTestHost.RaiseKey(control, Key.LeftCtrl);
                Assert.Same(MagnifierCursor.ZoomOut, control.Viewport.Cursor);
                control.Viewport.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
                });
                Assert.Equal(1d / 1.1, control.Zoom);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    [Fact]
    public void Page_textbox_navigates_the_active_pane_and_shows_page_of_total()
    {
        ViewerTestHost.RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(ViewerTestHost.SamplePath);
                window = ViewerTestHost.Show(control);
                Assert.Equal("1 (1 of 2)", control.PageNumberBox.Text);
                Click(control.SplitVerticalButton);
                ViewerTestHost.Until(() => control.SecondaryPageImage.Source is not null);
                Click(control.SecondaryTab);
                control.PageNumberBox.Text = "2";
                Assert.Equal(2, control.SecondaryPage);
                Assert.Equal(1, control.CurrentPage);
                Assert.Equal("2 (2 of 2)", control.PageNumberBox.Text);
                Click(control.PrimaryTab);
                Assert.Equal("1 (1 of 2)", control.PageNumberBox.Text);
            }
            finally
            {
                window?.Close();
                control.Dispose();
            }
        });
    }

    internal static byte[] HelloPdf()
    {
        return PagePdf(72, 72);
    }

    internal static byte[] PagePdf(int widthPoints, int heightPoints)
    {
        using var body = new MemoryStream();
        void Write(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            body.Write(bytes, 0, bytes.Length);
        }

        Write("%PDF-1.4\n");
        var offsets = new long[6];
        offsets[1] = body.Position;
        Write("1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n");
        offsets[2] = body.Position;
        Write("2 0 obj<</Type/Pages/Count 1/Kids[3 0 R]>>endobj\n");
        offsets[3] = body.Position;
        var boxWidth = widthPoints.ToString(CultureInfo.InvariantCulture);
        var boxHeight = heightPoints.ToString(CultureInfo.InvariantCulture);
        Write($"3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 {boxWidth} {boxHeight}]/Resources<</Font<</F1 5 0 R>>>>/Contents 4 0 R>>endobj\n");
        var stream = Encoding.ASCII.GetBytes("BT /F1 12 Tf 8 52 Td (Hello) Tj ET\n");
        offsets[4] = body.Position;
        Write($"4 0 obj<</Length {stream.Length.ToString(CultureInfo.InvariantCulture)}>>stream\n");
        body.Write(stream, 0, stream.Length);
        Write("endstream\nendobj\n");
        offsets[5] = body.Position;
        Write("5 0 obj<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>endobj\n");
        var xref = body.Position;
        Write("xref\n0 6\n");
        Write("0000000000 65535 f \n");
        for (var index = 1; index <= 5; index++)
        {
            Write(string.Create(CultureInfo.InvariantCulture, $"{offsets[index]:0000000000} 00000 n \n"));
        }

        Write($"trailer<</Size 6/Root 1 0 R>>\nstartxref\n{xref.ToString(CultureInfo.InvariantCulture)}\n%%EOF\n");
        return body.ToArray();
    }

    private static Size PageSize(Image image)
    {
        Assert.NotNull(image.Source);
        Assert.True(image.ActualWidth > 0 && image.ActualHeight > 0);
        return new Size(image.ActualWidth, image.ActualHeight);
    }

    private static void AssertHeld(Image image, double zoom, Size size)
    {
        Assert.NotNull(image.Source);
        Assert.Equal(size, PageSize(image));
        var scale = Assert.IsType<ScaleTransform>(image.LayoutTransform);
        Assert.Equal(zoom, scale.ScaleX);
        Assert.Equal(zoom, scale.ScaleY);
    }

    private static Point Offset(ScrollViewer viewport)
    {
        return new Point(viewport.HorizontalOffset, viewport.VerticalOffset);
    }

    internal static void Click(Button button)
    {
        var click = typeof(Button).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        click!.Invoke(button, null);
    }

    private static string BookmarkTitle(PdfViewerControl control)
    {
        return Assert.IsType<PdfBookmark>(control.Outline.SelectedItem).Title;
    }

    private static void SelectBookmark(PdfViewerControl control, int index)
    {
        control.Outline.UpdateLayout();
        var item = control.Outline.ItemContainerGenerator.ContainerFromIndex(index) as TreeViewItem
            ?? throw new InvalidOperationException("Bookmark is not in the tree.");
        item.IsSelected = true;
    }

    private static void Activate(ScrollViewer viewport)
    {
        viewport.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        });
    }

    private static Rect VisiblePage(PdfViewerControl control)
    {
        var source = control.PageImage.Source ?? throw new InvalidOperationException("The page has no bitmap.");
        var zoom = control.Zoom;
        var visible = new Rect(
            control.Viewport.HorizontalOffset / zoom,
            control.Viewport.VerticalOffset / zoom,
            control.Viewport.ViewportWidth / zoom,
            control.Viewport.ViewportHeight / zoom);
        visible.Intersect(new Rect(0, 0, source.Width, source.Height));
        return visible;
    }

    private static void AssertSameClip(PdfViewerControl control, ImageSource first, ImageSource? settled)
    {
        Assert.NotNull(settled);
        Assert.Equal(first.Width, settled.Width);
        Assert.Equal(first.Height, settled.Height);
        Assert.Same(BaseBitmap(first), BaseBitmap(settled));
        var visible = VisiblePage(control);
        var target = Math.Min(control.Zoom, PageImageScale.RenderZoom);
        var sharp = ClipBitmap(settled);
        Assert.Equal(Pixels(visible.Width, target), sharp.PixelWidth);
        Assert.Equal(Pixels(visible.Height, target), sharp.PixelHeight);
        Assert.True(sharp.DpiX > PageImageScale.FirstDpi, $"dpiX={sharp.DpiX}");
        Assert.True(sharp.DpiY > PageImageScale.FirstDpi, $"dpiY={sharp.DpiY}");
        var placed = Drawings(settled)[^1].Rect;
        Assert.True(
            Math.Abs(placed.X - visible.X) < 0.5
            && Math.Abs(placed.Y - visible.Y) < 0.5
            && Math.Abs(placed.Width - visible.Width) < 0.5
            && Math.Abs(placed.Height - visible.Height) < 0.5,
            $"clip {placed} visible {visible}");
    }

    internal static List<ImageDrawing> Drawings(ImageSource? source)
    {
        var drawing = Assert.IsType<DrawingImage>(source);
        var group = Assert.IsType<DrawingGroup>(drawing.Drawing);
        return group.Children.OfType<ImageDrawing>().ToList();
    }

    private static BitmapSource BaseBitmap(ImageSource? source)
    {
        var drawings = Drawings(source);
        Assert.NotEmpty(drawings);
        return Assert.IsAssignableFrom<BitmapSource>(drawings[0].ImageSource);
    }

    private static BitmapSource ClipBitmap(ImageSource? source)
    {
        var drawings = Drawings(source);
        Assert.NotEmpty(drawings);
        return Assert.IsAssignableFrom<BitmapSource>(drawings[^1].ImageSource);
    }

    private static int Pixels(double dips, double zoom)
    {
        return Math.Max(1, (int)Math.Ceiling(dips * zoom));
    }
}
