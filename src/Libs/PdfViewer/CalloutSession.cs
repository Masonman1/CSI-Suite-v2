using System.Windows;

namespace PdfViewer;

internal sealed class CalloutSession
{
    private bool _dragging;
    private Point _anchor;
    private Point _current;

    public bool IsDragging => _dragging;

    public Point Current => _current;

    public bool Moved => _dragging && Span(_anchor, _current) >= MarkupSession.MinimumSize;

    public void Press(Point pagePoint, Size pageSize)
    {
        _dragging = true;
        _anchor = PagePoint.Clamp(pagePoint, pageSize);
        _current = _anchor;
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return;
        }

        _current = PagePoint.Clamp(pagePoint, pageSize);
    }

    public bool ReleasePoint(out Point point)
    {
        point = _current;
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        return true;
    }

    public bool ReleaseBox(out Point start, out Point end)
    {
        start = default;
        end = default;
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        if (Math.Abs(_current.X - _anchor.X) < MarkupSession.MinimumSize
            || Math.Abs(_current.Y - _anchor.Y) < MarkupSession.MinimumSize)
        {
            return false;
        }

        start = new Point(Math.Min(_anchor.X, _current.X), Math.Min(_anchor.Y, _current.Y));
        end = new Point(Math.Max(_anchor.X, _current.X), Math.Max(_anchor.Y, _current.Y));
        return true;
    }

    public bool TryBox(out Point start, out Point end)
    {
        start = new Point(Math.Min(_anchor.X, _current.X), Math.Min(_anchor.Y, _current.Y));
        end = new Point(Math.Max(_anchor.X, _current.X), Math.Max(_anchor.Y, _current.Y));
        return _dragging;
    }

    public void Cancel()
    {
        _dragging = false;
    }

    private static double Span(Point start, Point end)
    {
        var width = end.X - start.X;
        var height = end.Y - start.Y;
        return Math.Sqrt((width * width) + (height * height));
    }
}
