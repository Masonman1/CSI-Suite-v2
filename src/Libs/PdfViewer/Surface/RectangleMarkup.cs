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

    public Rect Bounds { get; }

    public bool HitTest(Point point)
    {
        return Bounds.Contains(point);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawRectangle(null, Stroke, Bounds);
    }

    public DrawingGroup Adorners()
    {
        return new DrawingGroup();
    }

    private static Pen CreateStroke()
    {
        var pen = new Pen(Brushes.Black, 1);
        pen.Freeze();
        return pen;
    }
}
