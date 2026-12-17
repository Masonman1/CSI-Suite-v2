using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PdfViewer;

internal sealed class PageImageScale : IDisposable
{
    internal const double FirstDpi = 120;

    internal const double RenderDpi = 8 * PdfUnits.DipPerInch;

    private const double ClipSlack = 1;

    internal static readonly TimeSpan SettleInterval = TimeSpan.FromMilliseconds(120);

    internal static double FirstZoom => FirstDpi / PdfUnits.DipPerInch;

    internal static double RenderZoom => RenderDpi / PdfUnits.DipPerInch;

    private readonly DispatcherTimer _timer;
    private BitmapSource? _base;
    private BitmapSource? _clip;
    private Rect _clipRect;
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

    public Rect ViewportClip(Size page, Size viewport, Point offset, double viewZoom)
    {
        if (viewZoom <= 0 || page.Width <= 0 || page.Height <= 0 || viewport.Width <= 0 || viewport.Height <= 0)
        {
            return Rect.Empty;
        }

        var visible = new Rect(
            offset.X / viewZoom,
            offset.Y / viewZoom,
            viewport.Width / viewZoom,
            viewport.Height / viewZoom);
        visible.Intersect(new Rect(page));
        return visible;
    }

    public double TargetZoom(double viewZoom)
    {
        return CapPixelsPerPoint.Zoom(Math.Min(viewZoom, RenderZoom), _pageSize.Width, _pageSize.Height);
    }

    public bool Covers(double viewZoom, Rect visible)
    {
        if (_renderedZoom <= 0 || visible.IsEmpty)
        {
            return true;
        }

        if (TargetZoom(viewZoom) > _renderedZoom)
        {
            return false;
        }

        if (_clip is null || _clipRect.IsEmpty)
        {
            return true;
        }

        return Contains(_clipRect, visible);
    }

    internal static bool Contains(Rect clip, Rect visible)
    {
        return clip.Left <= visible.Left + ClipSlack
            && clip.Top <= visible.Top + ClipSlack
            && clip.Right + ClipSlack >= visible.Right
            && clip.Bottom + ClipSlack >= visible.Bottom;
    }

    public void ShowDrawing(Image target, DrawingImage drawing, Size pageSize, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(drawing);
        Cancel();
        _pageSize = pageSize;
        _renderedZoom = RenderZoom;
        _clip = null;
        _clipRect = Rect.Empty;
        _base = null;
        target.Stretch = Stretch.None;
        target.Source = drawing;
        Apply(target, viewZoom);
    }

    public void Show(Image target, PdfPageImage raster, Size pageSize, double renderedZoom, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        Cancel();
        _pageSize = pageSize;
        _renderedZoom = renderedZoom;
        _clip = null;
        _clipRect = Rect.Empty;
        _base = Freeze(raster, new Rect(pageSize));
        target.Stretch = Stretch.None;
        Publish(target);
        Apply(target, viewZoom);
    }

    public BitmapSource Composite(Image target, PdfPageImage raster, Rect clip, double renderedZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        if (_base is null)
        {
            throw new InvalidOperationException("A page base is required before a clip.");
        }

        Cancel();
        var bitmap = Freeze(raster, clip);
        Install(target, bitmap, clip, renderedZoom);
        return bitmap;
    }

    public void Place(Image target, BitmapSource clip, Rect clipRect, double renderedZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(clip);
        if (_base is null)
        {
            throw new InvalidOperationException("A page base is required before a clip.");
        }

        Cancel();
        Install(target, clip, clipRect, renderedZoom);
    }

    private void Install(Image target, BitmapSource clip, Rect clipRect, double renderedZoom)
    {
        _renderedZoom = renderedZoom;
        _clipRect = clipRect;
        _clip = clip;
        Publish(target);
    }

    public void Apply(Image target, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        _viewZoom = viewZoom;
        target.LayoutTransform = ZoomTransform(viewZoom);
    }

    internal static Transform ZoomTransform(double viewZoom)
    {
        if (viewZoom == 1)
        {
            return Transform.Identity;
        }

        var scale = new ScaleTransform(viewZoom, viewZoom);
        scale.Freeze();
        return scale;
    }

    public void Clear(Image target)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        Cancel();
        target.Source = null;
        target.LayoutTransform = Transform.Identity;
        _base = null;
        _clip = null;
        _clipRect = Rect.Empty;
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
        if (viewZoom <= 0 || target.Source is null || _pageSize.Width <= 0 || _pageSize.Height <= 0)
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

    public void Schedule(Action sharpen)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sharpen);
        Cancel();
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

    private void Publish(Image target)
    {
        var group = new DrawingGroup();
        if (_base is not null)
        {
            var page = new ImageDrawing(_base, new Rect(_pageSize));
            page.Freeze();
            group.Children.Add(page);
        }

        if (_clip is not null && !_clipRect.IsEmpty)
        {
            var placed = new ImageDrawing(_clip, _clipRect);
            placed.Freeze();
            group.Children.Add(placed);
        }

        group.Freeze();
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        target.Source = drawing;
    }

    private static BitmapSource Freeze(PdfPageImage raster, Rect rect)
    {
        var dpiX = rect.Width > 0 ? raster.Width / rect.Width * PdfUnits.DipPerInch : PdfUnits.DipPerInch;
        var dpiY = rect.Height > 0 ? raster.Height / rect.Height * PdfUnits.DipPerInch : PdfUnits.DipPerInch;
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
        return bitmap;
    }
}
