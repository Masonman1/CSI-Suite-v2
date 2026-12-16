using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextHighlightOverlay : PageOverlay
{
    private static readonly Brush HighlightFill = CreateHighlight();

    private readonly List<Rect> _highlights = [];

    public int HighlightCount => _highlights.Count;

    public void Show(IReadOnlyList<Rect> pageRects, double zoom)
    {
        _highlights.Clear();
        _highlights.AddRange(pageRects);
        StoreZoom(zoom);
        InvalidateVisual();
    }

    public void Clear()
    {
        _highlights.Clear();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        foreach (var highlight in _highlights)
        {
            drawingContext.DrawRectangle(HighlightFill, null, PageSpace.ToView(highlight, ViewZoom));
        }
    }

    private static Brush CreateHighlight()
    {
        var fill = (SolidColorBrush)OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey).Clone();
        fill.Opacity = OverlayResources.Get<double>(OverlayResources.HighlightOpacityKey);
        fill.Freeze();
        return fill;
    }
}
