using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupOverlay : FrameworkElement
{
    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private IReadOnlyList<TextMarkup> _text = Array.Empty<TextMarkup>();
    private PdfMarkup? _draft;
    private TextMarkup? _textDraft;
    private double _zoom = 1;

    public MarkupOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    internal bool IsShown => _markups.Count > 0 || _text.Count > 0 || _draft is not null || _textDraft is not null;

    public void Show(IReadOnlyList<PdfMarkup> markups, IReadOnlyList<TextMarkup> text, PdfMarkup? draft, TextMarkup? textDraft, double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(text);
        _markups = markups;
        _text = text;
        _draft = draft;
        _textDraft = textDraft;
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

        foreach (var markup in _text)
        {
            DrawText(drawingContext, markup);
        }

        if (_textDraft is TextMarkup textDraft)
        {
            DrawText(drawingContext, textDraft);
        }
    }

    private void Draw(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = Freeze(markup.Color);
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

    private void DrawText(DrawingContext drawingContext, TextMarkup markup)
    {
        var brush = Freeze(markup.Color);
        var origin = new Point(markup.Start.X * _zoom, markup.Start.Y * _zoom);
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            var end = new Point(markup.End.X * _zoom, markup.End.Y * _zoom);
            var rect = new Rect(origin, end);
            var pen = new Pen(brush, TextMarkupLayout.BorderDip * _zoom);
            pen.Freeze();
            drawingContext.DrawRectangle(null, pen, rect);
            DrawFormatted(drawingContext, markup, brush, origin, rect.Width, rect.Height, rect);
            return;
        }

        DrawFormatted(drawingContext, markup, brush, origin, null, null, null);
    }

    private void DrawFormatted(DrawingContext drawingContext, TextMarkup markup, Brush brush, Point origin, double? maxWidth, double? maxHeight, Rect? clip)
    {
        if (markup.Text.Length == 0)
        {
            return;
        }

        var formatted = TextMarkupLayout.Create(
            markup.Text,
            markup.FontSize * _zoom,
            brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip,
            maxWidth,
            maxHeight);
        if (clip is Rect rect)
        {
            drawingContext.PushClip(new RectangleGeometry(rect));
            drawingContext.DrawText(formatted, origin);
            drawingContext.Pop();
            return;
        }

        drawingContext.DrawText(formatted, origin);
    }

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
