using System.IO;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PageDetailRender : IDisposable
{
    internal const double PreviewDpi = 72;

    internal const double DetailDpi = 144;

    internal static double PreviewZoom => PreviewDpi / PdfLibrary.DipPerInch;

    internal static double DetailZoom => DetailDpi / PdfLibrary.DipPerInch;

    private readonly Dispatcher _dispatcher;
    private PdfPageRenderer.PdfPageRenderWork? _work;
    private int _ticket;
    private bool _disposed;

    public PageDetailRender(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    public void Start(PdfPageRenderer renderer, int page, Action<PdfPageImage> apply)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(apply);
        Cancel();
        var ticket = _ticket;
        _dispatcher.BeginInvoke(DispatcherPriority.Background, () => Step(renderer, page, ticket, apply));
    }

    public void Cancel()
    {
        _ticket++;
        _work?.Dispose();
        _work = null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Cancel();
    }

    private void Step(PdfPageRenderer renderer, int page, int ticket, Action<PdfPageImage> apply)
    {
        if (_disposed || ticket != _ticket)
        {
            return;
        }

        try
        {
            _work ??= renderer.Begin(page, DetailZoom, slice: true);
            if (ticket != _ticket || _work is null)
            {
                return;
            }

            if (!_work.Step(out var image))
            {
                _dispatcher.BeginInvoke(DispatcherPriority.Background, () => Step(renderer, page, ticket, apply));
                return;
            }

            _work.Dispose();
            _work = null;
            _dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                if (!_disposed && ticket == _ticket)
                {
                    apply(image);
                }
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException
            or InvalidDataException
            or ArgumentOutOfRangeException
            or ObjectDisposedException)
        {
            _work?.Dispose();
            _work = null;
        }
    }
}
