using System.Windows;

namespace PdfViewer;

internal sealed class CloudSession
{
    private readonly List<Point> _points = new();
    private bool _dragging;
    private Point _current;

    public void Press(Point pagePoint, Size pageSize)
    {
        _dragging = true;
        _points.Clear();
        _current = PagePoint.Clamp(pagePoint, pageSize);
        _points.Add(_current);
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return;
        }

        _current = PagePoint.Clamp(pagePoint, pageSize);
        if (Distance(_points[^1], _current) >= MarkupSession.MinimumSize)
        {
            _points.Add(_current);
        }
    }

    public bool TryPoints(out IReadOnlyList<Point> points)
    {
        points = Array.Empty<Point>();
        if (!_dragging || _points.Count == 0)
        {
            return false;
        }

        var extra = _current != _points[^1];
        if (_points.Count + (extra ? 1 : 0) < 2)
        {
            return false;
        }

        var copy = new Point[_points.Count + (extra ? 1 : 0)];
        for (var index = 0; index < _points.Count; index++)
        {
            copy[index] = _points[index];
        }

        if (extra)
        {
            copy[^1] = _current;
        }

        points = copy;
        return true;
    }

    public bool Release(out IReadOnlyList<Point> points)
    {
        points = Array.Empty<Point>();
        if (!_dragging)
        {
            return false;
        }

        var kept = TryPoints(out points) && Spans(points);
        _dragging = false;
        _points.Clear();
        if (!kept)
        {
            points = Array.Empty<Point>();
        }

        return kept;
    }

    public void Cancel()
    {
        _dragging = false;
        _points.Clear();
    }

    private static bool Spans(IReadOnlyList<Point> points)
    {
        if (points.Count < 2)
        {
            return false;
        }

        var length = 0.0;
        var minX = points[0].X;
        var minY = points[0].Y;
        var maxX = minX;
        var maxY = minY;
        for (var index = 1; index < points.Count; index++)
        {
            var point = points[index];
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
            length += Distance(points[index - 1], point);
        }

        return length >= MarkupSession.MinimumSize
            && (maxX - minX >= MarkupSession.MinimumSize || maxY - minY >= MarkupSession.MinimumSize);
    }

    private static double Distance(Point start, Point end)
    {
        var width = end.X - start.X;
        var height = end.Y - start.Y;
        return Math.Sqrt((width * width) + (height * height));
    }
}
