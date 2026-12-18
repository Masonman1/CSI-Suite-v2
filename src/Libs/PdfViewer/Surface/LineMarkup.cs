using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class LineMarkup : IMarkup
{
    private const double DefaultThickness = 1;
    private const double HitTolerance = 4;

    public LineMarkup(Point start, Point end)
    {
        Start = start;
        End = end;
        Thickness = DefaultThickness;
        Color = Colors.Black;
    }

    public Point Start { get; private set; }

    public Point End { get; private set; }

    public double Thickness { get; }

    public Color Color { get; }

    public Rect Bounds
    {
        get
        {
            var bounds = new Rect(Start, End);
            bounds.Inflate(HitTolerance, HitTolerance);
            return bounds;
        }
    }

    public bool HitTest(Point point)
    {
        var segment = End - Start;
        var closest = Start;
        if (segment.LengthSquared > 0)
        {
            var t = Math.Clamp(Vector.Multiply(point - Start, segment) / segment.LengthSquared, 0, 1);
            closest = Start + (segment * t);
        }

        return (point - closest).Length <= HitTolerance;
    }

    public bool HitsHandle(Point point)
    {
        return SurfaceHandle.Contains(Start, point) || SurfaceHandle.Contains(End, point);
    }

    public void Translate(Vector offset)
    {
        Start += offset;
        End += offset;
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawLine(CreatePen(), Start, End);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = CreatePen();
        context.DrawLine(pen, Start, End);
        SurfaceHandle.Draw(context, pen, Start);
        SurfaceHandle.Draw(context, pen, End);
        return group;
    }

    private Pen CreatePen()
    {
        var brush = new SolidColorBrush(Color);
        brush.Freeze();
        var pen = new Pen(brush, Thickness);
        pen.Freeze();
        return pen;
    }
}
