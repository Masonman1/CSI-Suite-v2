using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class SegmentMarkup : StrokeMarkup
{
    private const double HitTolerance = 4;

    protected SegmentMarkup(Point start, Point end, SurfaceStroke stroke)
        : base(stroke)
    {
        Start = start;
        End = end;
    }

    public Point Start { get; private set; }

    public Point End { get; private set; }

    public bool TryHandle(Point point, out bool start)
    {
        if (SurfaceHandle.Contains(Start, point))
        {
            start = true;
            return true;
        }

        if (SurfaceHandle.Contains(End, point))
        {
            start = false;
            return true;
        }

        start = false;
        return false;
    }

    public void MoveHandle(bool start, Point point)
    {
        if (start)
        {
            Start = point;
            return;
        }

        End = point;
    }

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
        return TryHandle(point, out _);
    }

    public override void Translate(Vector offset)
    {
        Start += offset;
        End += offset;
    }

    public override DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        Draw(context);
        var pen = StrokePen();
        SurfaceHandle.Draw(context, pen, Start);
        SurfaceHandle.Draw(context, pen, End);
        return group;
    }
}
