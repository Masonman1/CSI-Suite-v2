using System.Windows.Threading;

namespace Common.UI;

public static class DiscardedTaskFault
{
    public static void Observe(Task task, Dispatcher dispatcher, Action<string>? report)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _ = task.ContinueWith(
            finished =>
            {
                if (finished.IsCanceled)
                {
                    return;
                }

                if (!finished.IsFaulted || finished.Exception is null)
                {
                    return;
                }

                var fault = finished.Exception.GetBaseException();
                if (fault is OperationCanceledException)
                {
                    return;
                }

                if (report is null)
                {
                    return;
                }

                dispatcher.BeginInvoke(() => report(fault.Message));
            },
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
    }
}
