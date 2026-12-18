using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class LineMarkup : StrokeMarkup
{
    private const double HitTolerance = 4;

    public LineMarkup(Point start, Point end, SurfaceStroke stroke)
        : base(stroke)
    {
        Start = start;
        End = end;
    }

    public Point Start { get; private set; }

    public Point End { get; private set; }

    public override Rect Bounds
    {
        get
        {
            var bounds = new Rect(Start, End);
            bounds.Inflate(HitTolerance, HitTolerance);
            return bounds;
        }
    }

    public override bool HitTest(Point point)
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

    public override bool HitsHandle(Point point)
    {
        return SurfaceHandle.Contains(Start, point) || SurfaceHandle.Contains(End, point);
    }

    public override void Translate(Vector offset)
    {
        Start += offset;
        End += offset;
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawLine(StrokePen(), Start, End);
    }

    public override DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = StrokePen();
        context.DrawLine(pen, Start, End);
        SurfaceHandle.Draw(context, pen, Start);
        SurfaceHandle.Draw(context, pen, End);
        return group;
    }
}
