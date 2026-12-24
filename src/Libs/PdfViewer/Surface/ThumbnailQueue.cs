using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Common.UI;

namespace PdfViewer;

internal sealed class ThumbnailQueue : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Dictionary<int, BitmapSource> _images = [];
    private CancellationTokenSource? _cancel;
    private Func<bool>? _pause;
    private bool _disposed;

    public ThumbnailQueue(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    public event EventHandler<ThumbnailReadyEventArgs>? Ready;

    internal Action<string>? Report { get; set; }

    public bool TryGet(int page, out BitmapSource image)
    {
        lock (_images)
        {
            return _images.TryGetValue(page, out image!);
        }
    }

    public void Start(byte[] pdf, int pageCount, Func<bool>? pause = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(pdf);
        if (pageCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageCount));
        }

        Cancel();
        lock (_images)
        {
            _images.Clear();
        }

        Begin(pdf, pageCount, pause);
    }

    public void Continue(byte[] pdf, int pageCount, Func<bool>? pause = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(pdf);
        if (pageCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageCount));
        }

        Cancel();
        Begin(pdf, pageCount, pause);
    }

    private void Begin(byte[] pdf, int pageCount, Func<bool>? pause)
    {
        if (pageCount == 0)
        {
            return;
        }

        var cancel = new CancellationTokenSource();
        var token = cancel.Token;
        _cancel = cancel;
        _pause = pause;
        var job = new Task(() => Run(pdf, pageCount, token));
        var thread = new Thread(job.RunSynchronously)
        {
            IsBackground = true,
            Name = "PdfViewer.Thumbnails",
            Priority = ThreadPriority.BelowNormal
        };
        thread.Start();
        DiscardedTaskFault.Observe(job, _dispatcher, message => Report?.Invoke(message));
        _ = job.ContinueWith(
            _ => Release(cancel),
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
    }

    public void Cancel()
    {
        var cancel = _cancel;
        _cancel = null;
        if (cancel is null)
        {
            return;
        }

        cancel.Cancel();
    }

    private void Release(CancellationTokenSource cancel)
    {
        if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
        {
            DisposeSource(cancel);
            return;
        }

        _dispatcher.BeginInvoke(() => DisposeSource(cancel));
    }

    private void DisposeSource(CancellationTokenSource cancel)
    {
        if (ReferenceEquals(_cancel, cancel))
        {
            _cancel = null;
        }

        cancel.Dispose();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Cancel();
        lock (_images)
        {
            _images.Clear();
        }

        Ready = null;
        Report = null;
    }

    public void Run(byte[] pdf, int pageCount, CancellationToken cancellationToken)
    {
        try
        {
            RenderPages(pdf, pageCount, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (InvalidOperationException) when (Stopped())
        {
            return;
        }
    }

    private bool Stopped()
    {
        return _disposed || _dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished;
    }

    private void RenderPages(byte[] pdf, int pageCount, CancellationToken cancellationToken)
    {
        for (var page = 1; page <= pageCount; page++)
        {
            if (!WaitTurn(cancellationToken))
            {
                return;
            }

            if (TryGet(page, out _))
            {
                continue;
            }

            var image = PageBitmap.Render(pdf, page, BitmapDpi.Thumbnail).Image;
            if (cancellationToken.IsCancellationRequested || _disposed)
            {
                return;
            }

            Publish(page, image, cancellationToken);
        }
    }

    private bool WaitTurn(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && !_disposed)
        {
            var pause = _pause;
            if (pause is null || !pause())
            {
                return true;
            }

            Thread.Sleep(BitmapDpi.ThumbnailPauseMs);
        }

        return false;
    }

    private void Publish(int page, BitmapSource image, CancellationToken cancellationToken)
    {
        if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
        {
            return;
        }

        if (_dispatcher.CheckAccess())
        {
            Store(page, image, cancellationToken);
            return;
        }

        _dispatcher.BeginInvoke(() => Store(page, image, cancellationToken));
    }

    private void Store(int page, BitmapSource image, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested || _disposed)
        {
            return;
        }

        lock (_images)
        {
            _images[page] = image;
        }

        Ready?.Invoke(this, new ThumbnailReadyEventArgs(page, image));
    }
}
