using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Common.UI;
using Common.Core;
using Common.UI.Tests;

namespace PdfViewer.Tests;

internal static class ViewerTestHost
{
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

    internal static void Await(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        task.ContinueWith(_ => dispatcher.BeginInvoke(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }

    internal static T Await<T>(Task<T> task)
    {
        ArgumentNullException.ThrowIfNull(task);
        Await((Task)task);
        return task.GetAwaiter().GetResult();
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

    private static void Wait(TimeSpan time)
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

    private static void UseDipInput()
    {
        // DPI_AWARENESS_CONTEXT_UNAWARE. Layout measurements stay in DIPs.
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

    internal static void Open(DocumentSession session, string path)
    {
        ArgumentNullException.ThrowIfNull(session);
        Await(session.LoadAsync(path));
        if (session.PageCount > 0)
        {
            Await(session.EnsureRenderedAsync(1));
        }
    }

    internal static SurfacePageView PaneView(Grid pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        foreach (UIElement child in pane.Children)
        {
            if (child is SurfacePageView view)
            {
                return view;
            }
        }

        throw new InvalidOperationException("The pane has no page view.");
    }

    internal static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
}
