using System.IO;
using System.Runtime.ExceptionServices;
using PdfViewer;
using Xunit;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PdfViewer.Tests;

public sealed class PdfViewerControlTests
{
    private const int WmMouseMove = 0x0200;
    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;
    private const int MkLeft = 0x0001;

    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void Load_sets_page_count_current_page_zoom_and_bitmap()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(SamplePath);
            Assert.Equal(2, control.PageCount);
            Assert.Equal(1, control.CurrentPage);
            Assert.Equal(1d, control.Zoom);
            var bitmap = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
            Assert.Equal(96, bitmap.PixelWidth);
            Assert.Equal(96, bitmap.PixelHeight);
        });
    }

    [Fact]
    public void CurrentPage_accepts_second_page_and_rejects_out_of_range()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(SamplePath);
            control.CurrentPage = 2;
            Assert.Equal(2, control.CurrentPage);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CurrentPage = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CurrentPage = 3);
        });
    }

    [Fact]
    public void Zoom_rerenders_and_rejects_out_of_range()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            control.Load(SamplePath);
            control.Zoom = 2;
            Assert.Equal(2d, control.Zoom);
            var bitmap = Assert.IsAssignableFrom<BitmapSource>(control.PageImage.Source);
            Assert.Equal(192, bitmap.PixelWidth);
            Assert.Equal(192, bitmap.PixelHeight);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.Zoom = 4.1);
        });
    }

    [Fact]
    public void Mouse_wheel_zooms_and_clamps()
    {
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(SamplePath);
                window = Show(control);
                RaiseWheel(control, 120);
                Assert.Equal(1.1, control.Zoom);
                control.Zoom = 4;
                RaiseWheel(control, 120);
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
        RunSta(() =>
        {
            var control = new PdfViewerControl { Width = 120, Height = 120 };
            Window? window = null;
            try
            {
                control.Load(SamplePath);
                control.Zoom = 4;
                window = Show(control);
                control.Viewport.ScrollToHorizontalOffset(80);
                control.UpdateLayout();
                var start = control.Viewport.HorizontalOffset;
                Assert.True(
                    control.Viewport.ScrollableWidth > 50 && start > 40,
                    $"scrollable={control.Viewport.ScrollableWidth} start={start} extent={control.Viewport.ExtentWidth} viewport={control.Viewport.ViewportWidth}");

                GetCursorPos(out var savedCursor);
                try
                {
                    PostPointer(window, control.Viewport, new Point(40, 40), WmLButtonDown, (IntPtr)MkLeft);
                    PostPointer(window, control.Viewport, new Point(110, 40), WmMouseMove, (IntPtr)MkLeft);
                    var offset = control.Viewport.HorizontalOffset;
                    PostPointer(window, control.Viewport, new Point(110, 40), WmLButtonUp, IntPtr.Zero);
                    Assert.True(
                        offset < start,
                        $"start={start} offset={offset} pos={Mouse.GetPosition(control.Viewport)}");
                }
                finally
                {
                    SetCursorPos(savedCursor.X, savedCursor.Y);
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
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.Equal(new Rect(20, 30, 40, 40), Confirm(control));
            Assert.False(control.CropLayer.IsShown);
        });
    }

    [Fact]
    public void East_handle_then_enter_raises_resized_rectangle()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Drag(window, control.PageImage, new Point(60, 50), new Point(80, 50));
            Assert.Equal(new Rect(20, 30, 60, 40), Confirm(control));
        });
    }

    [Fact]
    public void Move_then_enter_raises_moved_rectangle()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Drag(window, control.PageImage, new Point(40, 50), new Point(50, 55));
            Assert.Equal(new Rect(30, 35, 40, 40), Confirm(control));
        });
    }

    [Fact]
    public void Escape_removes_rectangle_and_restores_pan()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            window.Width = 120;
            window.Height = 120;
            control.UpdateLayout();
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.True(control.CropLayer.IsShown);

            var raised = false;
            control.CropConfirmed += (_, _) => raised = true;
            RaiseKey(control, Key.Escape);
            Assert.False(raised);
            Assert.False(control.CropLayer.IsShown);

            control.Zoom = 4;
            control.Viewport.ScrollToHorizontalOffset(80);
            control.UpdateLayout();
            var start = control.Viewport.HorizontalOffset;
            Drag(window, control.Viewport, new Point(40, 40), new Point(110, 40));
            Assert.True(control.Viewport.HorizontalOffset < start, $"start={start} offset={control.Viewport.HorizontalOffset}");
        });
    }

    [Fact]
    public void Zoom_keeps_page_rectangle_until_enter()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            control.Zoom = 2;
            Assert.Equal(new Rect(20, 30, 40, 40), Confirm(control));
        });
    }

    [Fact]
    public void Page_change_drops_rectangle_without_confirming()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            Assert.True(control.CropLayer.IsShown);

            var raised = false;
            control.CropConfirmed += (_, _) => raised = true;
            control.CurrentPage = 2;
            RaiseKey(control, Key.Enter);
            Assert.False(raised);
            Assert.False(control.CropLayer.IsShown);
        });
    }

    [Fact]
    public void Closing_the_host_does_not_dispose_the_control()
    {
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            try
            {
                control.Load(SamplePath);
                window = Show(control);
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
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            try
            {
                control.Load(SamplePath);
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

    private static void RunShown(Action<PdfViewerControl> action)
    {
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            GetCursorPos(out var savedCursor);
            try
            {
                control.Load(SamplePath);
                window = ShowForPointer(control);
                action(control);
            }
            finally
            {
                SetCursorPos(savedCursor.X, savedCursor.Y);
                window?.Close();
                control.Dispose();
            }
        });
    }

    private static Rect Confirm(PdfViewerControl control)
    {
        Rect? confirmed = null;
        control.CropConfirmed += (_, rect) => confirmed = rect;
        RaiseKey(control, Key.Enter);
        return Assert.IsType<Rect>(confirmed);
    }

    private static void Drag(Window window, UIElement element, Point from, Point to)
    {
        PostPointer(window, element, from, WmLButtonDown, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmMouseMove, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmLButtonUp, IntPtr.Zero);
    }

    private static void RaiseKey(PdfViewerControl control, Key key)
    {
        var source = PresentationSource.FromVisual(control)
            ?? throw new InvalidOperationException("The viewer is not shown.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
            Source = control
        };
        control.RaiseEvent(args);
    }

    private static Window ShowForPointer(PdfViewerControl control)
    {
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            UseLayoutRounding = true,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            Width = 200,
            Height = 200,
            ShowInTaskbar = false,
            Topmost = true,
            Content = control
        };
        window.Show();
        control.UpdateLayout();
        return window;
    }

    private static Window Show(PdfViewerControl control)
    {
        var window = new Window
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 80,
            Top = 80,
            Width = 240,
            Height = 240,
            ShowInTaskbar = false,
            Topmost = true,
            Content = control
        };
        window.Show();
        control.UpdateLayout();
        return window;
    }

    private static void RaiseWheel(PdfViewerControl control, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta)
        {
            RoutedEvent = UIElement.PreviewMouseWheelEvent,
            Source = control
        };
        control.Viewport.RaiseEvent(args);
    }

    private static void PostPointer(Window window, UIElement element, Point point, int message, IntPtr wParam)
    {
        var screen = element.PointToScreen(point);
        SetCursorPos((int)Math.Round(screen.X), (int)Math.Round(screen.Y));

        var source = (HwndSource)PresentationSource.FromVisual(window)!;
        var inWindow = element.TranslatePoint(point, window);
        var device = source.CompositionTarget!.TransformToDevice.Transform(inWindow);
        var x = (int)Math.Round(device.X);
        var y = (int)Math.Round(device.Y);
        var lParam = (IntPtr)((y << 16) | (x & 0xFFFF));
        PostMessage(source.Handle, message, wParam, lParam);

        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
