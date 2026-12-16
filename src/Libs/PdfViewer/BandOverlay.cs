using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class BandOverlay : PageOverlay
{
    private static readonly Pen BandPen = CreateBandPen();

    private Rect _band;
    private bool _bandShown;

    public Rect Band => _bandShown && _band.Width > 0 && _band.Height > 0 ? _band : Rect.Empty;

    public void Show(Rect pageRect, double zoom)
    {
        _band = pageRect;
        _bandShown = true;
        StoreZoom(zoom);
        InvalidateVisual();
    }

    public void Hide()
    {
        _band = Rect.Empty;
        _bandShown = false;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!_bandShown)
        {
            return;
        }

        drawingContext.DrawRectangle(null, BandPen, PageSpace.ToView(_band, ViewZoom));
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
