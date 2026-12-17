using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupOverlay : PageOverlay
{
    private static readonly SolidColorBrush HandleStrokeBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleStrokeKey);
    private static readonly SolidColorBrush HandleFillBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleFillKey);
    private static readonly double HandleSize = OverlayResources.Get<double>(OverlayResources.HandleSizeKey);
    private static readonly double PenWidth = OverlayResources.Get<double>(OverlayResources.PenWidthKey);

    private IReadOnlyList<PdfMarkup> _markups = Array.Empty<PdfMarkup>();
    private IReadOnlyList<TextMarkup> _text = Array.Empty<TextMarkup>();
    private IReadOnlyList<StampMarkup> _stamps = Array.Empty<StampMarkup>();
    private IReadOnlyList<CalloutMarkup> _callouts = Array.Empty<CalloutMarkup>();
    private PdfMarkup? _draft;
    private TextMarkup? _textDraft;
    private StampMarkup? _stampDraft;
    private CalloutMarkup? _calloutDraft;
    private IReadOnlyList<PdfMarkup> _selected = Array.Empty<PdfMarkup>();
    private IReadOnlyList<CalloutMarkup> _selectedCallouts = Array.Empty<CalloutMarkup>();

    internal bool IsShown => _markups.Count > 0 || _text.Count > 0 || _stamps.Count > 0 || _callouts.Count > 0 || _draft is not null || _textDraft is not null || _stampDraft is not null || _calloutDraft is not null;

    public void Show(
        IReadOnlyList<PdfMarkup> markups,
        IReadOnlyList<TextMarkup> text,
        IReadOnlyList<StampMarkup> stamps,
        IReadOnlyList<CalloutMarkup> callouts,
        PdfMarkup? draft,
        TextMarkup? textDraft,
        StampMarkup? stampDraft,
        CalloutMarkup? calloutDraft,
        IReadOnlyList<PdfMarkup> selected,
        IReadOnlyList<CalloutMarkup> selectedCallouts,
        double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(stamps);
        ArgumentNullException.ThrowIfNull(callouts);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(selectedCallouts);
        _markups = markups;
        _text = text;
        _stamps = stamps;
        _callouts = callouts;
        _draft = draft;
        _textDraft = textDraft;
        _stampDraft = stampDraft;
        _calloutDraft = calloutDraft;
        _selected = selected;
        _selectedCallouts = selectedCallouts;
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

        foreach (var markup in _callouts)
        {
            DrawCallout(drawingContext, markup, IsSelected(markup));
        }

        if (_calloutDraft is CalloutMarkup calloutDraft)
        {
            DrawCallout(drawingContext, calloutDraft, selected: false);
        }

        foreach (var markup in _markups)
        {
            if (IsSelected(markup))
            {
                DrawHandles(drawingContext, markup);
            }
        }

        foreach (var markup in _callouts)
        {
            if (IsSelected(markup))
            {
                DrawCalloutHandles(drawingContext, markup);
            }
        }
    }

    private void DrawSelection(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey);
        var extra = OverlayResources.Get<double>(OverlayResources.SelectionExtraKey);
        var pen = new Pen(brush, markup.Thickness + extra);
        pen.Freeze();
        DrawStroke(drawingContext, markup, pen);
    }

    private void DrawHandles(DrawingContext drawingContext, PdfMarkup markup)
    {
        MarkupSession.VisitHandles(markup, (_, point) => DrawHandle(drawingContext, point));
    }

    private void DrawCalloutHandles(DrawingContext drawingContext, CalloutMarkup markup)
    {
        CalloutLayout.VisitHandles(markup, (_, point) => DrawHandle(drawingContext, point));
    }

    private void DrawHandle(DrawingContext drawingContext, Point point)
    {
        var size = HandleSize / ViewZoom;
        var half = size / 2;
        var pen = new Pen(HandleStrokeBrush, PenWidth / ViewZoom);
        pen.Freeze();
        drawingContext.DrawRectangle(
            HandleFillBrush,
            pen,
            new Rect(point.X - half, point.Y - half, size, size));
    }

    private void DrawCallout(DrawingContext drawingContext, CalloutMarkup markup, bool selected)
    {
        var brush = Freeze(markup.Color, markup.Opacity);
        var pen = new Pen(brush, markup.Thickness);
        pen.Freeze();
        if (selected)
        {
            var halo = new Pen(
                OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
                markup.Thickness + OverlayResources.Get<double>(OverlayResources.SelectionExtraKey));
            halo.Freeze();
            DrawCalloutGeometry(drawingContext, markup, halo, heads: false);
        }

        DrawCalloutGeometry(drawingContext, markup, pen, heads: true);
        var text = new TextMarkup(
            TextMarkupKind.TextBox,
            markup.Page,
            markup.Start,
            markup.End,
            markup.Text,
            markup.FontSize,
            markup.Color);
        var rect = new Rect(markup.Start, markup.End);
        DrawFormatted(drawingContext, text, brush, markup.Start, rect.Width, rect.Height, rect);
    }

    private static void DrawCalloutGeometry(DrawingContext drawingContext, CalloutMarkup markup, Pen pen, bool heads)
    {
        drawingContext.DrawRectangle(null, pen, new Rect(markup.Start, markup.End));
        foreach (var tip in markup.Leaders)
        {
            var arrow = CalloutLayout.Arrow(markup, tip);
            drawingContext.DrawLine(pen, arrow.Start, arrow.End);
            if (heads)
            {
                ArrowFigure.Draw(drawingContext, arrow, pen);
            }
        }
    }

    private void Draw(DrawingContext drawingContext, PdfMarkup markup)
    {
        var brush = Freeze(markup.Color, markup.Opacity);
        var pen = new Pen(brush, markup.Thickness);
        pen.Freeze();
        DrawStroke(drawingContext, markup, pen);
        ArrowFigure.Draw(drawingContext, markup, pen);
    }

    private static void DrawStroke(DrawingContext drawingContext, PdfMarkup markup, Pen pen)
    {
        if (markup.UsesLineBody)
        {
            drawingContext.DrawLine(pen, markup.Start, markup.End);
            return;
        }

        drawingContext.DrawRectangle(null, pen, new Rect(markup.Start, markup.End));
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

    private bool IsSelected(CalloutMarkup markup)
    {
        foreach (var selected in _selectedCallouts)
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
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            var rect = new Rect(markup.Start, markup.End);
            var pen = new Pen(brush, PenWidth);
            pen.Freeze();
            drawingContext.DrawRectangle(null, pen, rect);
            DrawFormatted(drawingContext, markup, brush, markup.Start, rect.Width, rect.Height, rect);
            return;
        }

        DrawFormatted(drawingContext, markup, brush, markup.Start, null, null, null);
    }

    private void DrawStamp(DrawingContext drawingContext, StampMarkup markup)
    {
        var bounds = StampMarkupLayout.Bounds(markup);
        if (markup.Image is BitmapSource image)
        {
            drawingContext.DrawImage(image, bounds);
            return;
        }

        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.StampInkKey);
        var pen = new Pen(brush, PenWidth);
        pen.Freeze();
        drawingContext.DrawRectangle(null, pen, bounds);
        var formatted = TextMarkupLayout.Create(
            StampMarkupLayout.Label(markup.Kind!.Value),
            OverlayResources.Get<double>(OverlayResources.StampLabelSizeKey) * markup.Scale,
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
            markup.FontSize,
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

    private static SolidColorBrush Freeze(Color color, double opacity)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity / PdfMarkup.MaximumOpacity };
        brush.Freeze();
        return brush;
    }
}
