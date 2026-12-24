using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using Common.UI;
using Xunit;

namespace Common.UI.Tests;

public sealed class DiscardedTaskFaultTests
{
    [Fact]
    public void Faulted_task_posts_the_unwrapped_message_on_the_ui_thread()
    {
        RunSta(dispatcher =>
        {
            string? posted = null;
            Thread? postedOn = null;
            DiscardedTaskFault.Observe(
                Task.FromException(new InvalidOperationException("clip failed")),
                dispatcher,
                message =>
                {
                    posted = message;
                    postedOn = Thread.CurrentThread;
                });
            Until(dispatcher, () => posted is not null);
            Assert.Equal("clip failed", posted);
            Assert.Equal(dispatcher.Thread, postedOn);
        });
    }

    [Fact]
    public void Cancelled_task_stays_silent()
    {
        RunSta(dispatcher =>
        {
            string? posted = null;
            DiscardedTaskFault.Observe(Task.FromCanceled(new CancellationToken(true)), dispatcher, message => posted = message);
            DiscardedTaskFault.Observe(Task.FromException(new OperationCanceledException()), dispatcher, message => posted = message);
            Drain(dispatcher);
            Assert.Null(posted);
        });
    }

    [Fact]
    public void Completed_task_stays_silent()
    {
        RunSta(dispatcher =>
        {
            string? posted = null;
            DiscardedTaskFault.Observe(Task.CompletedTask, dispatcher, message => posted = message);
            Drain(dispatcher);
            Assert.Null(posted);
        });
    }

    [Fact]
    public void Observe_null_task_throws()
    {
        RunSta(dispatcher =>
        {
            Assert.Throws<ArgumentNullException>(() => DiscardedTaskFault.Observe(null!, dispatcher, _ => { }));
        });
    }

    [Fact]
    public void Observe_null_dispatcher_throws()
    {
        Assert.Throws<ArgumentNullException>(() => DiscardedTaskFault.Observe(Task.CompletedTask, null!, _ => { }));
    }

    private static void Until(Dispatcher dispatcher, Func<bool> done)
    {
        var deadline = Environment.TickCount64 + 5000;
        while (!done())
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Timed out waiting for the discarded-task fault.");
            }

            Drain(dispatcher);
        }
    }

    private static void Drain(Dispatcher dispatcher)
    {
        dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        Thread.Sleep(15);
        dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void RunSta(Action<Dispatcher> action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action(Dispatcher.CurrentDispatcher);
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
}
