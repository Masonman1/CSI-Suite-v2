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
            _anchor = PagePoint.Clamp(pagePoint, pageSize);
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
            DragKind.Create => Normalize(_anchor, PagePoint.Clamp(pagePoint, pageSize)),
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
        return RectResize.Apply(origin, ToEdge(kind), pagePoint, pageSize, MinimumSize);
    }

    private static RectResize.Edge ToEdge(DragKind kind)
    {
        return kind switch
        {
            DragKind.North => RectResize.Edge.North,
            DragKind.NorthEast => RectResize.Edge.NorthEast,
            DragKind.East => RectResize.Edge.East,
            DragKind.SouthEast => RectResize.Edge.SouthEast,
            DragKind.South => RectResize.Edge.South,
            DragKind.SouthWest => RectResize.Edge.SouthWest,
            DragKind.West => RectResize.Edge.West,
            DragKind.NorthWest => RectResize.Edge.NorthWest,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    private static Rect Translate(Rect origin, Vector delta, Size pageSize)
    {
        var x = PagePoint.Clamp(origin.X + delta.X, 0, Math.Max(0, pageSize.Width - origin.Width));
        var y = PagePoint.Clamp(origin.Y + delta.Y, 0, Math.Max(0, pageSize.Height - origin.Height));
        return new Rect(x, y, origin.Width, origin.Height);
    }

    private static Rect Normalize(Point start, Point end)
    {
        return new Rect(
            new Point(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
            new Point(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y)));
    }
}
