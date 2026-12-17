using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupSession
{
    internal const double MinimumSize = 1;
    internal const double HitSlop = 3;

    private bool _dragging;
    private Point _anchor;
    private Point _current;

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

    public PdfMarkup? Draft(
        MarkupKind kind,
        int page,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends = ArrowEnds.End,
        ArrowHead head = ArrowHead.Filled,
        double headSize = ArrowEnd.DefaultSize)
    {
        if (!_dragging)
        {
            return null;
        }

        return Create(kind, page, color, thickness, opacity, ends, head, headSize);
    }

    public PdfMarkup? Release(
        MarkupKind kind,
        int page,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends = ArrowEnds.End,
        ArrowHead head = ArrowHead.Filled,
        double headSize = ArrowEnd.DefaultSize)
    {
        if (!_dragging)
        {
            return null;
        }

        _dragging = false;
        if (!IsKept(kind, _anchor, _current))
        {
            return null;
        }

        return Create(kind, page, color, thickness, opacity, ends, head, headSize);
    }

    public static bool Hits(PdfMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (IsArea(markup.Kind))
        {
            return Bounds(markup).Contains(pagePoint);
        }

        return DistanceToSegment(pagePoint, markup.Start, markup.End) <= Tolerance(markup);
    }

    public static bool Hits(PdfMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (pageRect.Width < 0 || pageRect.Height < 0)
        {
            return false;
        }

        if (IsArea(markup.Kind))
        {
            return Bounds(markup).IntersectsWith(pageRect);
        }

        var hit = pageRect;
        hit.Inflate(Tolerance(markup), Tolerance(markup));
        return SegmentIntersectsRect(markup.Start, markup.End, hit);
    }

    public static bool TryHitHandle(PdfMarkup markup, Point pagePoint, double handleSize, out MarkupHandle handle)
    {
        ArgumentNullException.ThrowIfNull(markup);
        handle = default;
        if (handleSize <= 0)
        {
            return false;
        }

        var half = handleSize / 2;
        var found = false;
        var kind = default(MarkupHandle);
        VisitHandles(markup, (candidate, point) =>
        {
            if (found || Math.Abs(pagePoint.X - point.X) > half || Math.Abs(pagePoint.Y - point.Y) > half)
            {
                return;
            }

            kind = candidate;
            found = true;
        });
        handle = kind;
        return found;
    }

    internal static Point HandlePoint(PdfMarkup markup, MarkupHandle handle)
    {
        ArgumentNullException.ThrowIfNull(markup);
        var found = markup.Start;
        var seen = false;
        VisitHandles(markup, (candidate, point) =>
        {
            if (candidate != handle)
            {
                return;
            }

            found = point;
            seen = true;
        });
        if (!seen)
        {
            throw new ArgumentOutOfRangeException(nameof(handle));
        }

        return found;
    }

    internal static void VisitHandles(PdfMarkup markup, Action<MarkupHandle, Point> visit)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(visit);
        if (markup.UsesLineBody)
        {
            visit(MarkupHandle.Start, markup.Start);
            visit(MarkupHandle.End, markup.End);
            return;
        }

        var bounds = new Rect(markup.Start, markup.End);
        var midX = bounds.Left + (bounds.Width / 2);
        var midY = bounds.Top + (bounds.Height / 2);
        visit(MarkupHandle.NorthWest, bounds.TopLeft);
        visit(MarkupHandle.NorthEast, bounds.TopRight);
        visit(MarkupHandle.SouthEast, bounds.BottomRight);
        visit(MarkupHandle.SouthWest, bounds.BottomLeft);
        visit(MarkupHandle.North, new Point(midX, bounds.Top));
        visit(MarkupHandle.East, new Point(bounds.Right, midY));
        visit(MarkupHandle.South, new Point(midX, bounds.Bottom));
        visit(MarkupHandle.West, new Point(bounds.Left, midY));
    }

    public void Cancel()
    {
        _dragging = false;
    }

    internal bool TryDrag(out Point anchor, out Point current)
    {
        anchor = _anchor;
        current = _current;
        return _dragging;
    }

    private static bool IsArea(MarkupKind kind)
    {
        return kind is MarkupKind.Rectangle or MarkupKind.Highlight;
    }

    private PdfMarkup Create(
        MarkupKind kind,
        int page,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends,
        ArrowHead head,
        double headSize)
    {
        var start = _anchor;
        var end = _current;
        if (IsArea(kind))
        {
            start = new Point(Math.Min(_anchor.X, _current.X), Math.Min(_anchor.Y, _current.Y));
            end = new Point(Math.Max(_anchor.X, _current.X), Math.Max(_anchor.Y, _current.Y));
        }

        return new PdfMarkup(kind, page, start, end, color, thickness, opacity, ends, head, headSize);
    }

    private static bool IsKept(MarkupKind kind, Point start, Point end)
    {
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);
        if (IsArea(kind))
        {
            return width >= MinimumSize && height >= MinimumSize;
        }

        return Math.Sqrt((width * width) + (height * height)) >= MinimumSize;
    }

    private static double Tolerance(PdfMarkup markup)
    {
        return Math.Max(markup.Thickness / 2, HitSlop);
    }

    private static Rect Bounds(PdfMarkup markup)
    {
        return new Rect(markup.Start, markup.End);
    }

    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        if (lengthSquared == 0)
        {
            return Distance(point, start);
        }

        var t = (((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared;
        t = Math.Clamp(t, 0, 1);
        return Distance(point, new Point(start.X + (t * dx), start.Y + (t * dy)));
    }

    internal static double Distance(Point first, Point second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private static bool SegmentIntersectsRect(Point start, Point end, Rect rect)
    {
        if (rect.Contains(start) || rect.Contains(end))
        {
            return true;
        }

        return SegmentsIntersect(start, end, rect.TopLeft, rect.TopRight)
            || SegmentsIntersect(start, end, rect.TopRight, rect.BottomRight)
            || SegmentsIntersect(start, end, rect.BottomRight, rect.BottomLeft)
            || SegmentsIntersect(start, end, rect.BottomLeft, rect.TopLeft);
    }

    private static bool SegmentsIntersect(Point a, Point b, Point c, Point d)
    {
        var first = Cross(c, d, a);
        var second = Cross(c, d, b);
        var third = Cross(a, b, c);
        var fourth = Cross(a, b, d);
        if (((first > 0 && second < 0) || (first < 0 && second > 0))
            && ((third > 0 && fourth < 0) || (third < 0 && fourth > 0)))
        {
            return true;
        }

        if (first == 0 && OnSegment(c, d, a))
        {
            return true;
        }

        if (second == 0 && OnSegment(c, d, b))
        {
            return true;
        }

        if (third == 0 && OnSegment(a, b, c))
        {
            return true;
        }

        return fourth == 0 && OnSegment(a, b, d);
    }

    private static double Cross(Point origin, Point end, Point point)
    {
        return ((point.X - origin.X) * (end.Y - origin.Y)) - ((point.Y - origin.Y) * (end.X - origin.X));
    }

    private static bool OnSegment(Point start, Point end, Point point)
    {
        return point.X >= Math.Min(start.X, end.X)
            && point.X <= Math.Max(start.X, end.X)
            && point.Y >= Math.Min(start.Y, end.Y)
            && point.Y <= Math.Max(start.Y, end.Y);
    }
}
