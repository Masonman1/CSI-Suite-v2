using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CropOverlay : FrameworkElement
{
    private static readonly SolidColorBrush RectangleBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey);
    private static readonly SolidColorBrush HandleStrokeBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleStrokeKey);
    private static readonly SolidColorBrush HandleFillBrush = OverlayResources.Get<SolidColorBrush>(OverlayResources.HandleFillKey);
    private static readonly double HandleSize = OverlayResources.Get<double>(OverlayResources.HandleSizeKey);
    private static readonly Pen RectanglePen = CreatePen(RectangleBrush);
    private static readonly Pen HandlePen = CreatePen(HandleStrokeBrush);

    private Rect _pageRectangle;
    private double _zoom = 1;
    private bool _shown;

    public CropOverlay()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    internal bool IsShown => _shown;

    public void Show(Rect pageRectangle, double zoom)
    {
        _pageRectangle = pageRectangle;
        _zoom = zoom;
        _shown = true;
        InvalidateVisual();
    }

    public void Hide()
    {
        _shown = false;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!_shown)
        {
            return;
        }

        var rect = new Rect(
            _pageRectangle.X * _zoom,
            _pageRectangle.Y * _zoom,
            _pageRectangle.Width * _zoom,
            _pageRectangle.Height * _zoom);
        drawingContext.DrawRectangle(null, RectanglePen, rect);

        var half = HandleSize / 2;
        DrawHandle(drawingContext, rect.TopLeft, half);
        DrawHandle(drawingContext, new Point(rect.Left + (rect.Width / 2), rect.Top), half);
        DrawHandle(drawingContext, rect.TopRight, half);
        DrawHandle(drawingContext, new Point(rect.Right, rect.Top + (rect.Height / 2)), half);
        DrawHandle(drawingContext, rect.BottomRight, half);
        DrawHandle(drawingContext, new Point(rect.Left + (rect.Width / 2), rect.Bottom), half);
        DrawHandle(drawingContext, rect.BottomLeft, half);
        DrawHandle(drawingContext, new Point(rect.Left, rect.Top + (rect.Height / 2)), half);
    }

    private static void DrawHandle(DrawingContext drawingContext, Point center, double half)
    {
        drawingContext.DrawRectangle(
            HandleFillBrush,
            HandlePen,
            new Rect(center.X - half, center.Y - half, HandleSize, HandleSize));
    }

    private static Pen CreatePen(Brush brush)
    {
        var pen = new Pen(brush, OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        return pen;
    }
}
