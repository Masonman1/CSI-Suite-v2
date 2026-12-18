using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class RectangleMarkup : IMarkup
{
    private const double HandleSize = 8;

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
        return HandleRect(Bounds.TopLeft).Contains(point)
            || HandleRect(Bounds.TopRight).Contains(point)
            || HandleRect(Bounds.BottomLeft).Contains(point)
            || HandleRect(Bounds.BottomRight).Contains(point);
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
        DrawHandle(context, Bounds.TopLeft);
        DrawHandle(context, Bounds.TopRight);
        DrawHandle(context, Bounds.BottomLeft);
        DrawHandle(context, Bounds.BottomRight);
        return group;
    }

    private static void DrawHandle(DrawingContext context, Point corner)
    {
        context.DrawRectangle(Brushes.White, Stroke, HandleRect(corner));
    }

    private static Rect HandleRect(Point corner)
    {
        return new Rect(corner.X - (HandleSize / 2), corner.Y - (HandleSize / 2), HandleSize, HandleSize);
    }

    private static Pen CreateStroke()
    {
        var pen = new Pen(Brushes.Black, 1);
        pen.Freeze();
        return pen;
    }
}
