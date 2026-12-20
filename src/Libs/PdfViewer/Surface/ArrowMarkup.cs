using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ArrowMarkup : StrokeMarkup
{
    private const double HitTolerance = 4;

    public ArrowMarkup(Point start, Point end, SurfaceStroke stroke)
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
        return SurfaceSegment.Hits(Start, End, point, HitTolerance) || HitsHandle(point);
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
        SurfaceArrow.Draw(context, StrokePen(), Start, End);
    }

    public override DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = StrokePen();
        SurfaceArrow.Draw(context, pen, Start, End);
        SurfaceHandle.Draw(context, pen, Start);
        SurfaceHandle.Draw(context, pen, End);
        return group;
    }
}
