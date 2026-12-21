using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class CloudMarkup : StrokeMarkup
{
    internal const int MinimumVertices = 3;

    private const double HitTolerance = 4;

    private readonly List<Point> _vertices;
    private readonly bool _closed;

    public CloudMarkup(IReadOnlyList<Point> vertices, SurfaceStroke stroke, bool closed = true)
        : base(stroke)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.Count < 2 || (closed && vertices.Count < MinimumVertices))
        {
            throw new ArgumentException("A cloud needs its vertices.", nameof(vertices));
        }

        _vertices = new List<Point>(vertices.Count);
        foreach (var vertex in vertices)
        {
            if (!double.IsFinite(vertex.X) || !double.IsFinite(vertex.Y))
            {
                throw new ArgumentException("A cloud needs its vertices.", nameof(vertices));
            }

            _vertices.Add(vertex);
        }

        _closed = closed;
    }

    public IReadOnlyList<Point> Vertices => _vertices;

    public override Rect Bounds
    {
        get
        {
            var bounds = new Rect(_vertices[0], _vertices[0]);
            for (var index = 1; index < _vertices.Count; index++)
            {
                bounds.Union(_vertices[index]);
            }

            bounds.Inflate(Scallop + HitTolerance, Scallop + HitTolerance);
            return bounds;
        }
    }

    public static bool IsValid(IReadOnlyList<Point> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.Count < MinimumVertices)
        {
            return false;
        }

        return Math.Abs(Area(vertices)) >= SurfaceHandle.MinimumSize * SurfaceHandle.MinimumSize;
    }

    internal static CloudMarkup Restore(IReadOnlyList<Point> vertices, SurfaceStroke stroke)
    {
        if (!IsValid(vertices))
        {
            throw new ArgumentException("A cloud needs its vertices.", nameof(vertices));
        }

        return new CloudMarkup(vertices, stroke);
    }

    public override bool HitTest(Point point)
    {
        if (HitsHandle(point) || Contains(point))
        {
            return true;
        }

        var last = _closed ? _vertices.Count : _vertices.Count - 1;
        for (var index = 0; index < last; index++)
        {
            var end = _vertices[(index + 1) % _vertices.Count];
            if (SurfaceSegment.Hits(_vertices[index], end, point, HitTolerance + Scallop))
            {
                return true;
            }
        }

        return false;
    }

    public override bool HitsHandle(Point point)
    {
        foreach (var vertex in _vertices)
        {
            if (SurfaceHandle.Contains(vertex, point))
            {
                return true;
            }
        }

        return false;
    }

    public void MoveHandle(int index, Point point)
    {
        _vertices[index] = point;
    }

    public override void Translate(Vector offset)
    {
        for (var index = 0; index < _vertices.Count; index++)
        {
            _vertices[index] += offset;
        }
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawGeometry(_closed ? FillBrush() : null, StrokePen(), Outline());
    }

    public override DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        Draw(context);
        var pen = StrokePen();
        foreach (var vertex in _vertices)
        {
            SurfaceHandle.Draw(context, pen, vertex);
        }

        return group;
    }

    private Geometry Outline()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var started = false;
            var outwardLeft = !_closed || Area(_vertices) >= 0;
            if (Invert)
            {
                outwardLeft = !outwardLeft;
            }
            var edges = _closed ? _vertices.Count : _vertices.Count - 1;
            for (var index = 0; index < edges; index++)
            {
                var start = _vertices[index];
                var end = _vertices[(index + 1) % _vertices.Count];
                started = AppendEdge(context, start, end, outwardLeft, started);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private bool AppendEdge(StreamGeometryContext context, Point start, Point end, bool outwardLeft, bool started)
    {
        var delta = end - start;
        var length = delta.Length;
        if (length <= 0)
        {
            return started;
        }

        var direction = delta / length;
        var count = Math.Max(1, (int)Math.Round(length / Scallop));
        var step = length / count;
        var sweep = outwardLeft ? SweepDirection.Clockwise : SweepDirection.Counterclockwise;
        for (var index = 0; index < count; index++)
        {
            var from = start + (direction * (index * step));
            var to = start + (direction * ((index + 1) * step));
            if (!started)
            {
                context.BeginFigure(from, isFilled: _closed, isClosed: _closed);
                started = true;
            }

            var radius = step / 2;
            context.ArcTo(to, new Size(radius, radius), 0, false, sweep, isStroked: true, isSmoothJoin: true);
        }

        return started;
    }

    private bool Contains(Point point)
    {
        if (!_closed)
        {
            return false;
        }

        var inside = false;
        for (int index = 0, previous = _vertices.Count - 1; index < _vertices.Count; previous = index++)
        {
            var current = _vertices[index];
            var prior = _vertices[previous];
            var crosses = (current.Y > point.Y) != (prior.Y > point.Y)
                && point.X < ((prior.X - current.X) * (point.Y - current.Y) / (prior.Y - current.Y)) + current.X;
            if (crosses)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    private static double Area(IReadOnlyList<Point> vertices)
    {
        double area = 0;
        for (int index = 0, previous = vertices.Count - 1; index < vertices.Count; previous = index++)
        {
            area += (vertices[previous].X * vertices[index].Y) - (vertices[index].X * vertices[previous].Y);
        }

        return area / 2;
    }
}
