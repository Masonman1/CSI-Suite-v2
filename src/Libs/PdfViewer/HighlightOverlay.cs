using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightOverlay : PageOverlay
{
    private static readonly double StrokeWidth = OverlayResources.Get<double>(OverlayResources.HighlightStrokeKey);

    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private PdfMarkup? _draft;

    public void Show(IReadOnlyList<PdfMarkup> markups, PdfMarkup? draft, double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        _markups = markups;
        _draft = draft;
        SetZoom(zoom);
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

    private static void Draw(DrawingContext drawingContext, PdfMarkup markup)
    {
        if (markup.Kind != MarkupKind.Highlight)
        {
            return;
        }

        var brush = MarkupInk.Brush(markup.Color, markup.Opacity);
        if (markup.FreeLine)
        {
            var pen = new Pen(brush, StrokeWidth)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round,
            };
            pen.Freeze();
            drawingContext.DrawLine(pen, markup.FreeStart, markup.FreeEnd);
            return;
        }

        foreach (var glyph in markup.Glyphs)
        {
            if (!glyph.IsEmpty)
            {
                drawingContext.DrawRectangle(brush, null, glyph);
            }
        }
    }
}
