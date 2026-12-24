namespace Common.Core;

public static class CancellationTokenDispose
{
    public static void After(Task work, CancellationTokenSource source)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(source);
        Schedule(work, source, second: null);
    }

    public static void After(Task work, CancellationTokenSource source, CancellationTokenSource second)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(second);
        Schedule(work, source, second);
    }

    private static void Schedule(Task work, CancellationTokenSource source, CancellationTokenSource? second)
    {
        _ = work.ContinueWith(
            _ =>
            {
                source.Dispose();
                second?.Dispose();
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
