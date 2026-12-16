using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupOverlay : PageOverlay
{
    private static readonly SolidColorBrush HandleStrokeBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleStrokeKey);
    private static readonly SolidColorBrush HandleFillBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleFillKey);
    private static readonly double HandleSize = OverlayResources.Get<double>(OverlayResources.HandleSizeKey);
    private static readonly Pen HandlePen = CreateHandlePen();

    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private IReadOnlyList<TextMarkup> _text = Array.Empty<TextMarkup>();
    private IReadOnlyList<StampMarkup> _stamps = Array.Empty<StampMarkup>();
    private PdfMarkup? _draft;
    private TextMarkup? _textDraft;
    private StampMarkup? _stampDraft;
    private IReadOnlyList<PdfMarkup> _selected = Array.Empty<PdfMarkup>();

    internal bool IsShown => _markups.Count > 0 || _text.Count > 0 || _stamps.Count > 0 || _draft is not null || _textDraft is not null || _stampDraft is not null;

    public void Show(IReadOnlyList<PdfMarkup> markups, IReadOnlyList<TextMarkup> text, IReadOnlyList<StampMarkup> stamps, PdfMarkup? draft, TextMarkup? textDraft, StampMarkup? stampDraft, IReadOnlyList<PdfMarkup> selected, double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(stamps);
        ArgumentNullException.ThrowIfNull(selected);
        _markups = markups;
        _text = text;
        _stamps = stamps;
        _draft = draft;
        _textDraft = textDraft;
        _stampDraft = stampDraft;
        _selected = selected;
        SetZoom(zoom);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        foreach (var markup in _markups)
        {
            if (IsSelected(markup))
            {
                DrawSelection(drawingContext, markup);
            }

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

        foreach (var markup in _markups)
        {
            if (IsSelected(markup))
            {
                DrawHandles(drawingContext, markup);
            }
        }
    }

    private void DrawSelection(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey);
        var extra = OverlayResources.Get<double>(OverlayResources.SelectionExtraKey);
        var pen = new Pen(brush, (markup.Thickness + extra) * Zoom);
        pen.Freeze();
        DrawStroke(drawingContext, markup, pen);
    }

    private void DrawHandles(DrawingContext drawingContext, PdfMarkup markup)
    {
        var half = HandleSize / 2;
        MarkupSession.VisitHandles(markup, (_, point) =>
        {
            var center = PageSpace.ToView(point, Zoom);
            drawingContext.DrawRectangle(
                HandleFillBrush,
                HandlePen,
                new Rect(center.X - half, center.Y - half, HandleSize, HandleSize));
        });
    }

    private void Draw(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = Freeze(markup.Color, markup.Opacity);
        var pen = new Pen(brush, markup.Thickness * Zoom);
        pen.Freeze();
        DrawStroke(drawingContext, markup, pen);
        ArrowFigure.Draw(drawingContext, markup, pen, Zoom);
    }

    private void DrawStroke(DrawingContext drawingContext, PdfMarkup markup, Pen pen)
    {
        if (markup.UsesLineBody)
        {
            drawingContext.DrawLine(pen, PageSpace.ToView(markup.Start, Zoom), PageSpace.ToView(markup.End, Zoom));
            return;
        }

        drawingContext.DrawRectangle(null, pen, PageSpace.ToView(new Rect(markup.Start, markup.End), Zoom));
    }

    private bool IsSelected(PdfMarkup markup)
    {
        foreach (var selected in _selected)
        {
            if (ReferenceEquals(selected, markup))
            {
                return true;
            }
        }

        return false;
    }

    private void DrawText(DrawingContext drawingContext, TextMarkup markup)
    {
        var brush = Freeze(markup.Color, PdfMarkup.MaximumOpacity);
        var origin = PageSpace.ToView(markup.Start, Zoom);
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            var rect = PageSpace.ToView(new Rect(markup.Start, markup.End), Zoom);
            var pen = new Pen(brush, OverlayResources.Get<double>(OverlayResources.PenWidthKey) * Zoom);
            pen.Freeze();
            drawingContext.DrawRectangle(null, pen, rect);
            DrawFormatted(drawingContext, markup, brush, origin, rect.Width, rect.Height, rect);
            return;
        }

        DrawFormatted(drawingContext, markup, brush, origin, null, null, null);
    }

    private void DrawStamp(DrawingContext drawingContext, StampMarkup markup)
    {
        var bounds = StampMarkupLayout.Bounds(markup, Zoom);
        if (markup.Image is BitmapSource image)
        {
            drawingContext.DrawImage(image, bounds);
            return;
        }

        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.StampInkKey);
        var pen = new Pen(brush, OverlayResources.Get<double>(OverlayResources.PenWidthKey) * Zoom);
        pen.Freeze();
        drawingContext.DrawRectangle(null, pen, bounds);
        var formatted = TextMarkupLayout.Create(
            StampMarkupLayout.Label(markup.Kind!.Value),
            OverlayResources.Get<double>(OverlayResources.StampLabelSizeKey) * markup.Scale * Zoom,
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
            markup.FontSize * Zoom,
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

    private static Pen CreateHandlePen()
    {
        var pen = new Pen(HandleStrokeBrush, OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        return pen;
    }

    private static SolidColorBrush Freeze(Color color, double opacity)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity / PdfMarkup.MaximumOpacity };
        brush.Freeze();
        return brush;
    }
}
