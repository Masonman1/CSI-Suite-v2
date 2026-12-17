using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Common.UI;
using Common.Core;
using Common.UI.Tests;
using PdfViewer;

namespace PdfViewer.Tests;

internal static class ViewerTestHost
{
    internal const int WmMouseMove = 0x0200;
    internal const int WmLButtonDown = 0x0201;
    internal const int WmLButtonUp = 0x0202;
    internal const int WmRButtonDown = 0x0204;
    internal const int WmRButtonUp = 0x0205;
    internal const int MkLeft = 0x0001;
    internal const int MkRight = 0x0002;

    internal static void RunShown(Action<PdfViewerControl> action, Func<UIElement>? host = null, double width = 200, double height = 200)
    {
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            GetCursorPos(out var savedCursor);
            try
            {
                control.Load(SamplePath);
                window = ShowForPointer(control, host?.Invoke(), width, height);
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

    internal static void Hover(Window window, UIElement element, Point at)
    {
        window.Activate();
        element.UpdateLayout();
        PostPointer(window, element, at, WmMouseMove, IntPtr.Zero);
    }

    internal static void RightClick(Window window, UIElement element, Point at)
    {
        window.Activate();
        element.UpdateLayout();
        Until(() => element.IsVisible && element is FrameworkElement laidOut && laidOut.ActualWidth > 0 && laidOut.ActualHeight > 0);
        PostPointer(window, element, at, WmMouseMove, IntPtr.Zero);
        PostPointer(window, element, at, WmRButtonDown, (IntPtr)MkRight);
        PostPointer(window, element, at, WmRButtonUp, IntPtr.Zero);
    }

    internal static void Drag(Window window, UIElement element, Point from, Point to)
    {
        window.Activate();
        element.UpdateLayout();
        Until(() => element.IsVisible && element is FrameworkElement laidOut && laidOut.ActualWidth > 0 && laidOut.ActualHeight > 0);
        PostPointer(window, element, from, WmMouseMove, IntPtr.Zero);
        PostPointer(window, element, from, WmLButtonDown, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmMouseMove, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmLButtonUp, IntPtr.Zero);
    }

    internal static void RaiseKey(PdfViewerControl control, Key key, UIElement? target = null)
    {
        RaiseKey(control, key, Keyboard.PreviewKeyDownEvent, target);
    }

    internal static void RaiseKeyUp(PdfViewerControl control, Key key)
    {
        RaiseKey(control, key, Keyboard.PreviewKeyUpEvent, null);
    }

    private static void RaiseKey(PdfViewerControl control, Key key, RoutedEvent routedEvent, UIElement? target)
    {
        var element = target ?? control;
        var source = PresentationSource.FromVisual(element)
            ?? throw new InvalidOperationException(target is null ? "The viewer is not shown." : "The focused element is not shown.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
        {
            RoutedEvent = routedEvent,
            Source = element
        };
        element.RaiseEvent(args);
    }

    internal static Window ShowForPointer(PdfViewerControl control, UIElement? host = null, double width = 200, double height = 200)
    {
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            UseLayoutRounding = true,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            Width = width,
            Height = height,
            ShowInTaskbar = false,
            Topmost = true,
            Content = HostedContent(control, host)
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

    private static UIElement HostedContent(PdfViewerControl control, UIElement? host)
    {
        if (host is null)
        {
            return control;
        }

        var root = new DockPanel();
        DockPanel.SetDock(host, Dock.Top);
        root.Children.Add(host);
        root.Children.Add(control);
        return root;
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

    internal static void Run(Action action)
    {
        Exception? failure = null;
        using var done = new ManualResetEventSlim(false);
        AppDispatcher.Value.BeginInvoke(() =>
        {
            void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs args)
            {
                failure ??= args.Exception;
                args.Handled = true;
            }

            Dispatcher.CurrentDispatcher.UnhandledException += OnUnhandled;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure ??= ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.UnhandledException -= OnUnhandled;
                done.Set();
            }
        });
        done.Wait();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    internal static void Until(Func<bool> done, int milliseconds = 2000)
    {
        ArgumentNullException.ThrowIfNull(done);
        var deadline = Environment.TickCount64 + milliseconds;
        while (!done())
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Timed out waiting for the page bitmap.");
            }

            Wait(TimeSpan.FromMilliseconds(15));
        }
    }

    internal sealed class StateWait
    {
        private Task? _pending;
        private WindowPlacement? _loaded;

        public bool Is(UIPersistence store, string state)
        {
            if (_pending is null)
            {
                _loaded = new WindowPlacement();
                _pending = Task.Run(() => _loaded.LoadAsync(store));
            }

            if (!_pending.IsCompleted)
            {
                return false;
            }

            try
            {
                _pending.GetAwaiter().GetResult();
                var match = _loaded!.State == state;
                _pending = null;
                return match;
            }
            catch (Exception ex) when (PersistenceFault.Is(ex))
            {
                _pending = null;
                return false;
            }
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
        ThemeManagerTests.EnsurePack();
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

    private static readonly Lazy<Dispatcher> AppDispatcher = new(Start);

    private static Dispatcher Start()
    {
        Dispatcher? dispatcher = null;
        using var ready = new ManualResetEventSlim(false);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var application = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                ThemeManager.Apply(application.Resources);
                dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            ready.Set();
            if (failure is null)
            {
                Dispatcher.Run();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        ready.Wait();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return dispatcher!;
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
