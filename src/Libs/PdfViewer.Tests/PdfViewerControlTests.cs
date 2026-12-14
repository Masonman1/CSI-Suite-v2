using System.IO;
using System.Runtime.ExceptionServices;
using PdfViewer;
using Xunit;
using System.Runtime.InteropServices;
using System.Windows;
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
