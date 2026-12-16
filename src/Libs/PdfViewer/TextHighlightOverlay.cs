using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextHighlightOverlay : FrameworkElement
{
    private static readonly Brush HighlightFill = CreateHighlight();

    private readonly List<Rect> _highlights = [];
    private double _zoom = 1;

    public TextHighlightOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    public int HighlightCount => _highlights.Count;

    public void Show(IReadOnlyList<Rect> pageRects, double zoom)
    {
        _highlights.Clear();
        _highlights.AddRange(pageRects);
        _zoom = zoom;
        InvalidateVisual();
    }

    public void Clear()
    {
        _highlights.Clear();
        InvalidateVisual();
    }

    public void SetZoom(double zoom)
    {
        _zoom = zoom;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var zoom = _zoom <= 0 ? 1 : _zoom;
        foreach (var highlight in _highlights)
        {
            drawingContext.DrawRectangle(HighlightFill, null, PageSpace.ToView(highlight, zoom));
        }
    }

    private static Brush CreateHighlight()
    {
        var fill = (SolidColorBrush)OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey).Clone();
        fill.Opacity = 0.35;
        fill.Freeze();
        return fill;
    }
}
