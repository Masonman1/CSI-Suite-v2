using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleMarkup : StrokeMarkup
{
    private Rect _bounds;

    public RectangleMarkup(Point start, Point end, SurfaceStroke stroke)
        : base(stroke)
    {
        _bounds = new Rect(start, end);
    }

    public override Rect Bounds => _bounds;

    public override bool HitTest(Point point)
    {
        return Bounds.Contains(point) || HitsHandle(point);
    }

    public override bool HitsHandle(Point point)
    {
        return SurfaceHandle.Contains(Bounds.TopLeft, point)
            || SurfaceHandle.Contains(Bounds.TopRight, point)
            || SurfaceHandle.Contains(Bounds.BottomLeft, point)
            || SurfaceHandle.Contains(Bounds.BottomRight, point);
    }

    public void SetBox(Rect box)
    {
        _bounds = box;
    }

    public override void Translate(Vector offset)
    {
        _bounds = Rect.Offset(_bounds, offset);
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(FillBrush(), StrokePen(), Bounds);
    }

    public override DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = StrokePen();
        context.DrawRectangle(null, pen, Bounds);
        SurfaceHandle.Draw(context, pen, Bounds.TopLeft);
        SurfaceHandle.Draw(context, pen, Bounds.TopRight);
        SurfaceHandle.Draw(context, pen, Bounds.BottomLeft);
        SurfaceHandle.Draw(context, pen, Bounds.BottomRight);
        return group;
    }
}
