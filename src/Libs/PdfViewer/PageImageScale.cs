using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class PageImageScale : IDisposable
{
    private Size _pageSize;
    private double _viewZoom = 1;
    private bool _disposed;

    public Size PageSize => _pageSize;

    public Size DisplaySize => new(_pageSize.Width * _viewZoom, _pageSize.Height * _viewZoom);

    public void Show(Image target, DrawingImage drawing, Size pageSize, double viewZoom)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(drawing);
        _pageSize = pageSize;
        target.Stretch = Stretch.None;
        target.Source = drawing;
        Apply(target, viewZoom);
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
        target.Source = null;
        target.LayoutTransform = Transform.Identity;
        _pageSize = default;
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

    public void Dispose()
    {
        _disposed = true;
    }
}
