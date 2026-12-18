using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleMarkup : IMarkup
{
    internal static Pen Stroke { get; } = CreateStroke();

    public RectangleMarkup(Point start, Point end)
    {
        Bounds = new Rect(start, end);
    }

    public Rect Bounds { get; private set; }

    public bool HitTest(Point point)
    {
        return Bounds.Contains(point);
    }

    public bool HitsHandle(Point point)
    {
        return SurfaceHandle.Contains(Bounds.TopLeft, point)
            || SurfaceHandle.Contains(Bounds.TopRight, point)
            || SurfaceHandle.Contains(Bounds.BottomLeft, point)
            || SurfaceHandle.Contains(Bounds.BottomRight, point);
    }

    public void Translate(Vector offset)
    {
        Bounds = Rect.Offset(Bounds, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(null, Stroke, Bounds);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        context.DrawRectangle(null, Stroke, Bounds);
        SurfaceHandle.Draw(context, Stroke, Bounds.TopLeft);
        SurfaceHandle.Draw(context, Stroke, Bounds.TopRight);
        SurfaceHandle.Draw(context, Stroke, Bounds.BottomLeft);
        SurfaceHandle.Draw(context, Stroke, Bounds.BottomRight);
        return group;
    }

    private static Pen CreateStroke()
    {
        var pen = new Pen(Brushes.Black, 1);
        pen.Freeze();
        return pen;
    }
}
