using System.Windows;

namespace PdfViewer;

internal class PageOverlay : FrameworkElement
{
    private double _zoom = 1;

    protected PageOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    protected double Zoom => _zoom;

    protected double ViewZoom => _zoom <= 0 ? 1 : _zoom;

    public void SetZoom(double zoom)
    {
        StoreZoom(zoom);
        InvalidateVisual();
    }

    protected void StoreZoom(double zoom)
    {
        _zoom = zoom;
    }
}
