using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class StaScheduler : TaskScheduler, IDisposable
{
    private readonly BlockingCollection<Task> _tasks = [];
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _disposed;

    [SuppressMessage("NDepend", "ND2500:DontCreateThreadsExplicitly", Justification = "single STA thread owner for PDFium/WPF bitmap work, with IsBackground=true.")]
    public StaScheduler()
    {
        var thread = new Thread(Loop)
        {
            IsBackground = true,
            Name = "PdfViewer.Sta"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public Task<T> Run<T>(Func<T> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        ObjectDisposedException.ThrowIf(_disposed, this);
        return Task.Factory.StartNew(work, cancellationToken, TaskCreationOptions.DenyChildAttach, this);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tasks.CompleteAdding();
        _ = _stopped.Task.ContinueWith(
            _ => _tasks.Dispose(),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    protected override void QueueTask(Task task)
    {
        _tasks.Add(task);
    }

    protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued)
    {
        return false;
    }

    protected override IEnumerable<Task>? GetScheduledTasks()
    {
        return _tasks.ToArray();
    }

    private void Loop()
    {
        try
        {
            foreach (var task in _tasks.GetConsumingEnumerable())
            {
                TryExecuteTask(task);
            }
        }
        finally
        {
            _stopped.TrySetResult();
        }
    }
}
