using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupOverlay : FrameworkElement
{
    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private PdfMarkup? _draft;
    private double _zoom = 1;

    public MarkupOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    internal bool IsShown => _markups.Count > 0 || _draft is not null;

    public void Show(IReadOnlyList<PdfMarkup> markups, PdfMarkup? draft, double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        _markups = markups;
        _draft = draft;
        _zoom = zoom;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        foreach (var markup in _markups)
        {
            Draw(drawingContext, markup);
        }

        if (_draft is PdfMarkup draft)
        {
            Draw(drawingContext, draft);
        }
    }

    private void Draw(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = new SolidColorBrush(markup.Color);
        brush.Freeze();
        var pen = new Pen(brush, markup.Thickness * _zoom);
        pen.Freeze();
        var start = new Point(markup.Start.X * _zoom, markup.Start.Y * _zoom);
        var end = new Point(markup.End.X * _zoom, markup.End.Y * _zoom);
        if (markup.Kind == MarkupKind.Line)
        {
            drawingContext.DrawLine(pen, start, end);
            return;
        }

        drawingContext.DrawRectangle(null, pen, new Rect(start, end));
    }
}
