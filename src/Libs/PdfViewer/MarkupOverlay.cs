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
    private IReadOnlyList<CloudMarkup> _clouds = Array.Empty<CloudMarkup>();
    private PdfMarkup? _draft;
    private TextMarkup? _textDraft;
    private StampMarkup? _stampDraft;
    private CalloutMarkup? _calloutDraft;
    private bool _leaderDraft;
    private CloudMarkup? _cloudDraft;
    private IReadOnlyList<PdfMarkup> _selected = Array.Empty<PdfMarkup>();
    private IReadOnlyList<CalloutMarkup> _selectedCallouts = Array.Empty<CalloutMarkup>();
    private IReadOnlyList<CloudMarkup> _selectedClouds = Array.Empty<CloudMarkup>();
    private IReadOnlyList<StampMarkup> _selectedStamps = Array.Empty<StampMarkup>();
    private IReadOnlyList<TextMarkup> _selectedText = Array.Empty<TextMarkup>();
    private CalloutMarkup? _editingCallout;

    internal bool IsShown => _markups.Count > 0 || _text.Count > 0 || _stamps.Count > 0 || _callouts.Count > 0 || _clouds.Count > 0 || _draft is not null || _textDraft is not null || _stampDraft is not null || _calloutDraft is not null || _cloudDraft is not null;

    public void Show(
        IReadOnlyList<PdfMarkup> markups,
        IReadOnlyList<TextMarkup> text,
        IReadOnlyList<StampMarkup> stamps,
        IReadOnlyList<CalloutMarkup> callouts,
        IReadOnlyList<CloudMarkup> clouds,
        PdfMarkup? draft,
        TextMarkup? textDraft,
        StampMarkup? stampDraft,
        CalloutMarkup? calloutDraft,
        CloudMarkup? cloudDraft,
        IReadOnlyList<PdfMarkup> selected,
        IReadOnlyList<CalloutMarkup> selectedCallouts,
        IReadOnlyList<CloudMarkup> selectedClouds,
        IReadOnlyList<StampMarkup> selectedStamps,
        IReadOnlyList<TextMarkup> selectedText,
        CalloutMarkup? editingCallout,
        bool leaderDraft,
        double zoom)
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(stamps);
        ArgumentNullException.ThrowIfNull(callouts);
        ArgumentNullException.ThrowIfNull(clouds);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(selectedCallouts);
        ArgumentNullException.ThrowIfNull(selectedClouds);
        ArgumentNullException.ThrowIfNull(selectedStamps);
        ArgumentNullException.ThrowIfNull(selectedText);
        _markups = markups;
        _text = text;
        _stamps = stamps;
        _callouts = callouts;
        _clouds = clouds;
        _draft = draft;
        _textDraft = textDraft;
        _stampDraft = stampDraft;
        _calloutDraft = calloutDraft;
        _leaderDraft = leaderDraft;
        _cloudDraft = cloudDraft;
        _selected = selected;
        _selectedCallouts = selectedCallouts;
        _selectedClouds = selectedClouds;
        _selectedStamps = selectedStamps;
        _selectedText = selectedText;
        _editingCallout = editingCallout;
        SetZoom(zoom);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        foreach (var markup in _markups)
        {
            if (IsSelected(markup, _selected) && markup.Kind != MarkupKind.Highlight)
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
            DrawStamp(drawingContext, markup, IsSelected(markup, _selectedStamps));
        }

        if (_stampDraft is StampMarkup stampDraft)
        {
            DrawStamp(drawingContext, stampDraft, selected: false);
        }

        foreach (var markup in _callouts)
        {
            DrawCallout(drawingContext, markup, IsSelected(markup, _selectedCallouts));
        }

        if (_calloutDraft is CalloutMarkup calloutDraft)
        {
            if (_leaderDraft)
            {
                DrawLeaderDraft(drawingContext, calloutDraft);
            }
            else
            {
                DrawCallout(drawingContext, calloutDraft, selected: false);
            }
        }

        foreach (var markup in _clouds)
        {
            DrawCloud(drawingContext, markup, IsSelected(markup, _selectedClouds));
        }

        if (_cloudDraft is CloudMarkup cloudDraft)
        {
            DrawCloud(drawingContext, cloudDraft, selected: false);
        }

        foreach (var markup in _markups)
        {
            if (IsSelected(markup, _selected))
            {
                DrawHandles<MarkupHandle>(drawingContext, visit => MarkupSession.VisitHandles(markup, visit));
            }
        }

        foreach (var markup in _callouts)
        {
            if (IsSelected(markup, _selectedCallouts) && !ReferenceEquals(markup, _editingCallout))
            {
                CalloutLayout.VisitHandles(markup, (_, point) => DrawHandle(drawingContext, point));
            }
        }

        foreach (var markup in _clouds)
        {
            if (IsSelected(markup, _selectedClouds))
            {
                DrawHandles<MarkupHandle>(drawingContext, visit => CloudLayout.VisitHandles(markup, visit));
            }
        }

        foreach (var markup in _stamps)
        {
            if (IsSelected(markup, _selectedStamps))
            {
                DrawHandles<MarkupHandle>(drawingContext, visit => MarkupSession.VisitHandles(StampMarkupLayout.BoundsMarkup(markup), visit));
            }
        }

        foreach (var markup in _selectedText)
        {
            DrawTypewriterFrame(drawingContext, markup);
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

    private void DrawHandles<THandle>(DrawingContext drawingContext, Action<Action<THandle, Point>> visit)
    {
        visit((_, point) => DrawHandle(drawingContext, point));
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

    private void DrawLeaderDraft(DrawingContext drawingContext, CalloutMarkup markup)
    {
        DrawCalloutGeometry(drawingContext, markup, BorderPen(markup), heads: true, box: false);
    }

    private void DrawCallout(DrawingContext drawingContext, CalloutMarkup markup, bool selected)
    {
        var editing = ReferenceEquals(markup, _editingCallout);
        var rect = new Rect(markup.Start, markup.End);
        if (!editing)
        {
            DrawFill(drawingContext, markup, rect);
        }

        if (selected && !editing)
        {
            var halo = new Pen(
                OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
                markup.Thickness + OverlayResources.Get<double>(OverlayResources.SelectionExtraKey));
            halo.Freeze();
            DrawCalloutGeometry(drawingContext, markup, halo, heads: false, box: true);
        }

        DrawCalloutGeometry(drawingContext, markup, BorderPen(markup), heads: true, box: !editing);
        if (editing)
        {
            return;
        }

        var inner = CalloutLayout.TextBounds(rect);
        if (inner.Width <= 0 || inner.Height <= 0 || markup.Text.Length == 0)
        {
            return;
        }

        var text = new TextMarkup(
            TextMarkupKind.TextBox,
            markup.Page,
            markup.Start,
            markup.End,
            markup.Text,
            markup.FontSize,
            markup.TextColor,
            markup.Style);
        var ink = new SolidColorBrush(markup.TextColor);
        ink.Freeze();
        DrawFormatted(drawingContext, text, ink, inner.Location, inner.Width, inner.Height, rect);
    }

    private static void DrawFill(DrawingContext drawingContext, CalloutMarkup markup, Rect rect)
    {
        if (markup.FillColor.A == 0 || markup.FillOpacity <= 0)
        {
            return;
        }

        var brush = MarkupInk.Brush(markup.FillColor, markup.FillOpacity);
        brush.Freeze();
        drawingContext.DrawRectangle(brush, null, rect);
    }

    private static Pen BorderPen(CalloutMarkup markup)
    {
        var brush = new SolidColorBrush(markup.Color);
        brush.Freeze();
        var pen = new Pen(brush, markup.Thickness);
        pen.Freeze();
        return pen;
    }

    private void DrawCloud(DrawingContext drawingContext, CloudMarkup markup, bool selected)
    {
        if (selected)
        {
            var halo = new Pen(
                OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
                markup.Thickness + OverlayResources.Get<double>(OverlayResources.SelectionExtraKey));
            halo.Freeze();
            CloudFigure.Draw(drawingContext, markup, halo);
        }

        var brush = MarkupInk.Brush(markup.Color, markup.Opacity);
        var pen = new Pen(brush, markup.Thickness);
        pen.Freeze();
        CloudFigure.Draw(drawingContext, markup, pen);
    }

    private static void DrawCalloutGeometry(DrawingContext drawingContext, CalloutMarkup markup, Pen pen, bool heads, bool box)
    {
        if (box)
        {
            drawingContext.DrawRectangle(null, pen, new Rect(markup.Start, markup.End));
        }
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
        if (markup.Kind == MarkupKind.Highlight)
        {
            return;
        }

        var brush = MarkupInk.Brush(markup.Color, markup.Opacity);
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

    private static bool IsSelected<T>(T markup, IReadOnlyList<T> selected)
        where T : class
    {
        foreach (var item in selected)
        {
            if (ReferenceEquals(item, markup))
            {
                return true;
            }
        }

        return false;
    }

    private void DrawText(DrawingContext drawingContext, TextMarkup markup)
    {
        var brush = MarkupInk.Brush(markup.Color, PdfMarkup.MaximumOpacity);
        if (markup.Kind == TextMarkupKind.TextBox)
        {
            var rect = new Rect(markup.Start, markup.End);
            var pen = new Pen(brush, PenWidth);
            pen.Freeze();
            drawingContext.DrawRectangle(null, pen, rect);
            DrawFormatted(drawingContext, markup, brush, markup.Start, rect.Width, rect.Height, rect);
            return;
        }

        var dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        DrawFormatted(drawingContext, markup, brush, TextMarkupLayout.Origin(markup, dip), null, null, null);
    }

    private void DrawTypewriterFrame(DrawingContext drawingContext, TextMarkup markup)
    {
        var bounds = TextMarkupLayout.Frame(markup);
        if (bounds.IsEmpty)
        {
            return;
        }

        var pen = new Pen(OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey), PenWidth / ViewZoom);
        pen.Freeze();
        drawingContext.DrawRectangle(null, pen, bounds);
        TextMarkupLayout.VisitCorners(markup, point => DrawHandle(drawingContext, point));
    }

    private void DrawStamp(DrawingContext drawingContext, StampMarkup markup, bool selected)
    {
        var bounds = StampMarkupLayout.Bounds(markup);
        if (selected)
        {
            var halo = new Pen(OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey), PenWidth);
            halo.Freeze();
            drawingContext.DrawRectangle(null, halo, bounds);
        }

        if (markup.Drawing is DrawingImage drawing)
        {
            drawingContext.DrawImage(drawing, bounds);
            return;
        }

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
            maxHeight,
            markup.Style);
        if (clip is Rect rect)
        {
            drawingContext.PushClip(new RectangleGeometry(rect));
            drawingContext.DrawText(formatted, origin);
            drawingContext.Pop();
            return;
        }

        drawingContext.DrawText(formatted, origin);
    }
}
