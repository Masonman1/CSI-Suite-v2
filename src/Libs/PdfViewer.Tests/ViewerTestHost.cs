using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PdfViewer;

namespace PdfViewer.Tests;

internal static class ViewerTestHost
{
    internal const int WmMouseMove = 0x0200;
    internal const int WmLButtonDown = 0x0201;
    internal const int WmLButtonUp = 0x0202;
    internal const int MkLeft = 0x0001;

    internal static void RunShown(Action<PdfViewerControl> action)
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

    internal static void Drag(Window window, UIElement element, Point from, Point to)
    {
        PostPointer(window, element, from, WmLButtonDown, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmMouseMove, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmLButtonUp, IntPtr.Zero);
    }

    internal static void RaiseKey(PdfViewerControl control, Key key)
    {
        RaiseKey(control, key, Keyboard.PreviewKeyDownEvent);
    }

    internal static void RaiseKeyUp(PdfViewerControl control, Key key)
    {
        RaiseKey(control, key, Keyboard.PreviewKeyUpEvent);
    }

    private static void RaiseKey(PdfViewerControl control, Key key, RoutedEvent routedEvent)
    {
        var source = PresentationSource.FromVisual(control)
            ?? throw new InvalidOperationException("The viewer is not shown.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
        {
            RoutedEvent = routedEvent,
            Source = control
        };
        control.RaiseEvent(args);
    }

    internal static Window ShowForPointer(PdfViewerControl control)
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
        WaitForPage(control);
        return window;
    }

    internal static Window Show(PdfViewerControl control, double width = 240, double height = 240)
    {
        var window = new Window
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 80,
            Top = 80,
            Width = width,
            Height = height,
            ShowInTaskbar = false,
            Topmost = true,
            Content = control
        };
        window.Show();
        control.UpdateLayout();
        WaitForPage(control);
        return window;
    }

    private static void WaitForPage(PdfViewerControl control)
    {
        if (control.PageCount > 0)
        {
            Until(() => control.PageImage.Source is not null);
        }
    }

    internal static void Wait(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = time };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    internal static void Until(Func<bool> done)
    {
        ArgumentNullException.ThrowIfNull(done);
        var deadline = Environment.TickCount64 + 2000;
        while (!done())
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Timed out waiting for the page bitmap.");
            }

            Wait(TimeSpan.FromMilliseconds(15));
        }
    }

    internal static void RaiseWheel(PdfViewerControl control, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta)
        {
            RoutedEvent = UIElement.PreviewMouseWheelEvent,
            Source = control
        };
        control.Viewport.RaiseEvent(args);
    }

    internal static Color Pixel(FrameworkElement element, int x, int y)
    {
        element.UpdateLayout();
        var width = Math.Max(1, (int)Math.Ceiling(element.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(element.ActualHeight));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var pixels = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);
        return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
    }

    internal static void PostPointer(Window window, UIElement element, Point point, int message, IntPtr wParam)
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

    internal static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                UseDipInput();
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

    internal static void UseDipInput()
    {
        // DPI_AWARENESS_CONTEXT_UNAWARE. Posted pointer coordinates stay in DIPs.
        SetThreadDpiAwarenessContext(new IntPtr(-1));
    }

    internal static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);

    [DllImport("user32.dll")]
    internal static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    internal static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT
    {
        public int X;
        public int Y;
    }
}
