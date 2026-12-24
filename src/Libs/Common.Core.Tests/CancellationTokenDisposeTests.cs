using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class CancellationTokenDisposeTests
{
    [Fact]
    public void After_disposes_only_after_the_task_finishes()
    {
        using var started = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        var source = new CancellationTokenSource();
        var token = source.Token;
        var work = Task.Run(() =>
        {
            started.Set();
            release.Wait();
            _ = token.WaitHandle;
        });
        CancellationTokenDispose.After(work, source);
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));
        _ = token.WaitHandle;
        release.Set();
        var deadline = Environment.TickCount64 + 5000;
        while (!work.IsCompleted)
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Timed out waiting for the task to finish.");
            }

            Thread.Sleep(15);
        }

        Assert.True(work.IsCompletedSuccessfully);
        UntilDisposed(source);
    }

    [Fact]
    public void After_disposes_both_sources_after_the_task_finishes()
    {
        var first = new CancellationTokenSource();
        var second = new CancellationTokenSource();
        var firstToken = first.Token;
        var secondToken = second.Token;
        var work = Task.CompletedTask;
        CancellationTokenDispose.After(work, first, second);
        UntilDisposed(first);
        UntilDisposed(second);
        Assert.Throws<ObjectDisposedException>(() => firstToken.WaitHandle);
        Assert.Throws<ObjectDisposedException>(() => secondToken.WaitHandle);
    }

    [Fact]
    public void After_null_task_throws()
    {
        using var source = new CancellationTokenSource();
        Assert.Throws<ArgumentNullException>(() => CancellationTokenDispose.After(null!, source));
    }

    [Fact]
    public void After_null_source_throws()
    {
        Assert.Throws<ArgumentNullException>(() => CancellationTokenDispose.After(Task.CompletedTask, null!));
    }

    [Fact]
    public void After_null_second_source_throws()
    {
        using var source = new CancellationTokenSource();
        Assert.Throws<ArgumentNullException>(() => CancellationTokenDispose.After(Task.CompletedTask, source, null!));
    }

    private static void UntilDisposed(CancellationTokenSource source)
    {
        var deadline = Environment.TickCount64 + 5000;
        while (true)
        {
            try
            {
                _ = source.Token.WaitHandle;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Timed out waiting for the cancellation source to be disposed.");
            }

            Thread.Sleep(15);
        }
    }
}
