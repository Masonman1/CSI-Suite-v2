using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupOverlay : FrameworkElement
{
    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private IReadOnlyList<TextMarkup> _text = Array.Empty<TextMarkup>();
    private IReadOnlyList<StampMarkup> _stamps = Array.Empty<StampMarkup>();
    private PdfMarkup? _draft;
    private TextMarkup? _textDraft;
    private StampMarkup? _stampDraft;
    private double _zoom = 1;

    public MarkupOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    internal bool IsShown => _markups.Count > 0 || _text.Count > 0 || _stamps.Count > 0 || _draft is not null || _textDraft is not null || _stampDraft is not null;

    public void Show(IReadOnlyList<PdfMarkup> markups, IReadOnlyList<TextMarkup> text, IReadOnlyList<StampMarkup> stamps, PdfMarkup? draft, TextMarkup? textDraft, StampMarkup? stampDraft, double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(stamps);
        _markups = markups;
        _text = text;
        _stamps = stamps;
        _draft = draft;
        _textDraft = textDraft;
        _stampDraft = stampDraft;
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

        foreach (var markup in _stamps)
        {
            DrawStamp(drawingContext, markup);
        }

        if (_stampDraft is StampMarkup stampDraft)
        {
            DrawStamp(drawingContext, stampDraft);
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
            var pen = new Pen(brush, OverlayResources.Get<double>(OverlayResources.PenWidthKey) * _zoom);
            pen.Freeze();
            drawingContext.DrawRectangle(null, pen, rect);
            DrawFormatted(drawingContext, markup, brush, origin, rect.Width, rect.Height, rect);
            return;
        }

        DrawFormatted(drawingContext, markup, brush, origin, null, null, null);
    }

    private void DrawStamp(DrawingContext drawingContext, StampMarkup markup)
    {
        var bounds = StampMarkupLayout.Bounds(markup, _zoom);
        if (markup.Image is BitmapSource image)
        {
            drawingContext.DrawImage(image, bounds);
            return;
        }

        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.StampInkKey);
        var pen = new Pen(brush, OverlayResources.Get<double>(OverlayResources.PenWidthKey) * _zoom);
        pen.Freeze();
        drawingContext.DrawRectangle(null, pen, bounds);
        var formatted = TextMarkupLayout.Create(
            StampMarkupLayout.Label(markup.Kind!.Value),
            OverlayResources.Get<double>(OverlayResources.StampLabelSizeKey) * markup.Scale * _zoom,
            brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip,
            bounds.Width,
            bounds.Height);
        var origin = new Point(
            bounds.X + Math.Max(0, (bounds.Width - formatted.Width) / 2),
            bounds.Y + Math.Max(0, (bounds.Height - formatted.Height) / 2));
        drawingContext.PushClip(new RectangleGeometry(bounds));
        drawingContext.DrawText(formatted, origin);
        drawingContext.Pop();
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
