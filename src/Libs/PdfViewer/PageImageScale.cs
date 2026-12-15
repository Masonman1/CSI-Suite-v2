using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PageImageScale : IDisposable
{
    internal const double RenderDpi = 288;

    internal static readonly TimeSpan SettleInterval = TimeSpan.FromMilliseconds(150);

    internal static double RenderZoom => RenderDpi / PdfLibrary.DipPerInch;

    private readonly DispatcherTimer _timer;
    private Size _pageSize;
    private double _renderedZoom;
    private double _viewZoom = 1;
    private Action? _sharpen;
    private int _ticket;
    private int _scheduledTicket;
    private bool _disposed;

    public PageImageScale()
    {
        _timer = new DispatcherTimer { Interval = SettleInterval };
        _timer.Tick += OnTick;
    }

    public Size PageSize => _pageSize;

    public Size DisplaySize => new(_pageSize.Width * _viewZoom, _pageSize.Height * _viewZoom);

    public double RenderedZoom => _renderedZoom;

    public void Show(Image target, PdfPageImage raster, double renderedZoom, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        Cancel();
        _pageSize = new Size(raster.Width / renderedZoom, raster.Height / renderedZoom);
        _renderedZoom = renderedZoom;
        target.Stretch = Stretch.None;
        Assign(target, raster);
        Apply(target, viewZoom);
    }

    public void Replace(Image target, PdfPageImage raster, double renderedZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        Cancel();
        _renderedZoom = renderedZoom;
        Assign(target, raster);
    }

    public void Apply(Image target, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        _viewZoom = viewZoom;
        target.LayoutTransform = viewZoom == 1
            ? Transform.Identity
            : new ScaleTransform(viewZoom, viewZoom);
    }

    public void Clear(Image target)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        Cancel();
        target.Source = null;
        target.LayoutTransform = Transform.Identity;
        _pageSize = default;
        _renderedZoom = 0;
        _viewZoom = 1;
    }

    public Point ToPage(Point view)
    {
        return view;
    }

    public bool TryToPage(Image target, Point view, double viewZoom, out Point page)
    {
        ArgumentNullException.ThrowIfNull(target);
        page = default;
        if (viewZoom <= 0 || target.Source is not BitmapSource || _pageSize.Width <= 0 || _pageSize.Height <= 0)
        {
            return false;
        }

        if (view.X < 0 || view.Y < 0 || view.X > _pageSize.Width || view.Y > _pageSize.Height)
        {
            return false;
        }

        page = view;
        return true;
    }

    public void Schedule(double viewZoom, Action sharpen)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sharpen);
        Cancel();
        if (viewZoom <= _renderedZoom)
        {
            return;
        }

        _scheduledTicket = _ticket;
        _sharpen = sharpen;
        _timer.Start();
    }

    public void Cancel()
    {
        _ticket++;
        _sharpen = null;
        _timer.Stop();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Cancel();
        _timer.Tick -= OnTick;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _timer.Stop();
        if (_disposed || _scheduledTicket != _ticket)
        {
            return;
        }

        var sharpen = _sharpen;
        _sharpen = null;
        sharpen?.Invoke();
    }

    private void Assign(Image target, PdfPageImage raster)
    {
        var dpiX = _pageSize.Width > 0 ? raster.Width / _pageSize.Width * PdfLibrary.DipPerInch : PdfLibrary.DipPerInch;
        var dpiY = _pageSize.Height > 0 ? raster.Height / _pageSize.Height * PdfLibrary.DipPerInch : PdfLibrary.DipPerInch;
        var bitmap = new WriteableBitmap(
            raster.Width,
            raster.Height,
            dpiX,
            dpiY,
            PixelFormats.Bgra32,
            null);
        bitmap.WritePixels(
            new Int32Rect(0, 0, raster.Width, raster.Height),
            raster.Pixels,
            raster.Width * 4,
            0);
        bitmap.Freeze();
        target.Source = bitmap;
    }
}
