using System.Windows;

namespace PdfViewer;

internal sealed class CropSession
{
    private const double MinimumSize = 1;

    private enum DragKind
    {
        None,
        Create,
        Move,
        North,
        NorthEast,
        East,
        SouthEast,
        South,
        SouthWest,
        West,
        NorthWest
    }

    private DragKind _drag = DragKind.None;
    private Point _anchor;
    private Rect _origin;

    public Rect? Rectangle { get; private set; }

    public void Clear()
    {
        _drag = DragKind.None;
        Rectangle = null;
    }

    public void Press(Point pagePoint, Size pageSize, double handleSize)
    {
        var hit = HitTest(pagePoint, handleSize);
        if (hit == DragKind.None || Rectangle is not Rect existing)
        {
            _drag = DragKind.Create;
            _anchor = ClampPoint(pagePoint, pageSize);
            Rectangle = new Rect(_anchor, new Size(0, 0));
            return;
        }

        _drag = hit;
        _origin = existing;
        _anchor = pagePoint;
    }

    public void Move(Point pagePoint, Size pageSize)
    {
        if (_drag == DragKind.None)
        {
            return;
        }

        Rectangle = _drag switch
        {
            DragKind.Create => Normalize(_anchor, ClampPoint(pagePoint, pageSize)),
            DragKind.Move => Translate(_origin, pagePoint - _anchor, pageSize),
            _ => Resize(_origin, _drag, pagePoint, pageSize)
        };
    }

    public void Release()
    {
        if (_drag == DragKind.Create
            && Rectangle is Rect rect
            && (rect.Width < MinimumSize || rect.Height < MinimumSize))
        {
            Rectangle = null;
        }

        _drag = DragKind.None;
    }

    private DragKind HitTest(Point pagePoint, double handleSize)
    {
        if (Rectangle is not Rect rect || handleSize <= 0)
        {
            return DragKind.None;
        }

        var half = handleSize / 2;
        if (Hits(pagePoint, rect.TopLeft, half))
        {
            return DragKind.NorthWest;
        }

        if (Hits(pagePoint, rect.TopRight, half))
        {
            return DragKind.NorthEast;
        }

        if (Hits(pagePoint, rect.BottomRight, half))
        {
            return DragKind.SouthEast;
        }

        if (Hits(pagePoint, rect.BottomLeft, half))
        {
            return DragKind.SouthWest;
        }

        if (Hits(pagePoint, new Point(rect.Left + (rect.Width / 2), rect.Top), half))
        {
            return DragKind.North;
        }

        if (Hits(pagePoint, new Point(rect.Right, rect.Top + (rect.Height / 2)), half))
        {
            return DragKind.East;
        }

        if (Hits(pagePoint, new Point(rect.Left + (rect.Width / 2), rect.Bottom), half))
        {
            return DragKind.South;
        }

        if (Hits(pagePoint, new Point(rect.Left, rect.Top + (rect.Height / 2)), half))
        {
            return DragKind.West;
        }

        return rect.Contains(pagePoint) ? DragKind.Move : DragKind.None;
    }

    private static bool Hits(Point pagePoint, Point center, double half)
    {
        return Math.Abs(pagePoint.X - center.X) <= half && Math.Abs(pagePoint.Y - center.Y) <= half;
    }

    private static Rect Resize(Rect origin, DragKind kind, Point pagePoint, Size pageSize)
    {
        var left = origin.Left;
        var top = origin.Top;
        var right = origin.Right;
        var bottom = origin.Bottom;

        if (kind is DragKind.West or DragKind.NorthWest or DragKind.SouthWest)
        {
            left = Clamp(pagePoint.X, 0, right - MinimumSize);
        }

        if (kind is DragKind.East or DragKind.NorthEast or DragKind.SouthEast)
        {
            right = Clamp(pagePoint.X, left + MinimumSize, pageSize.Width);
        }

        if (kind is DragKind.North or DragKind.NorthWest or DragKind.NorthEast)
        {
            top = Clamp(pagePoint.Y, 0, bottom - MinimumSize);
        }

        if (kind is DragKind.South or DragKind.SouthWest or DragKind.SouthEast)
        {
            bottom = Clamp(pagePoint.Y, top + MinimumSize, pageSize.Height);
        }

        return new Rect(new Point(left, top), new Point(right, bottom));
    }

    private static Rect Translate(Rect origin, Vector delta, Size pageSize)
    {
        var x = Clamp(origin.X + delta.X, 0, Math.Max(0, pageSize.Width - origin.Width));
        var y = Clamp(origin.Y + delta.Y, 0, Math.Max(0, pageSize.Height - origin.Height));
        return new Rect(x, y, origin.Width, origin.Height);
    }

    private static Rect Normalize(Point start, Point end)
    {
        return new Rect(
            new Point(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
            new Point(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y)));
    }

    private static Point ClampPoint(Point pagePoint, Size pageSize)
    {
        return new Point(Clamp(pagePoint.X, 0, pageSize.Width), Clamp(pagePoint.Y, 0, pageSize.Height));
    }

    private static double Clamp(double value, double min, double max)
    {
        return Math.Clamp(value, min, max);
    }
}
