using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class BandOverlay : FrameworkElement
{
    private static readonly Pen BandPen = CreateBandPen();

    private Rect _band;
    private bool _bandShown;
    private double _zoom = 1;

    public BandOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    public Rect Band => _bandShown && _band.Width > 0 && _band.Height > 0 ? _band : Rect.Empty;

    public void Show(Rect pageRect, double zoom)
    {
        _band = pageRect;
        _bandShown = true;
        _zoom = zoom;
        InvalidateVisual();
    }

    public void Hide()
    {
        _band = Rect.Empty;
        _bandShown = false;
        InvalidateVisual();
    }

    public void SetZoom(double zoom)
    {
        _zoom = zoom;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!_bandShown)
        {
            return;
        }

        var zoom = _zoom <= 0 ? 1 : _zoom;
        drawingContext.DrawRectangle(null, BandPen, PageSpace.ToView(_band, zoom));
    }

    private static Pen CreateBandPen()
    {
        var pen = new Pen(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey),
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        return pen;
    }
}
