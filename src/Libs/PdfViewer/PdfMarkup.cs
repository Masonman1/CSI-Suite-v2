using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal enum MarkupKind
{
    Line,
    Rectangle,
    Arrow
}

internal enum MarkupHandle
{
    Start,
    End,
    North,
    East,
    South,
    West,
    NorthEast,
    NorthWest,
    SouthEast,
    SouthWest
}

internal sealed class PdfMarkup
{
    internal const double MinimumOpacity = 0;
    internal const double MaximumOpacity = 100;

    public PdfMarkup(
        MarkupKind kind,
        int page,
        Point start,
        Point end,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends = ArrowEnds.End,
        ArrowHead head = ArrowHead.Filled,
        double headSize = ArrowEnd.DefaultSize)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (!ArrowEnd.IsSize(headSize))
        {
            throw new ArgumentOutOfRangeException(nameof(headSize));
        }

        Kind = kind;
        Page = page;
        Start = start;
        End = end;
        Color = color;
        Thickness = thickness;
        Opacity = opacity;
        Ends = ends;
        Head = head;
        HeadSize = headSize;
    }

    public MarkupKind Kind { get; }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public Color Color { get; }

    public double Thickness { get; }

    public double Opacity { get; }

    public ArrowEnds Ends { get; }

    public ArrowHead Head { get; }

    public double HeadSize { get; }

    internal bool UsesLineBody => Kind is MarkupKind.Line or MarkupKind.Arrow;

    public PdfMarkup With(Color color, double thickness, double opacity)
    {
        return new PdfMarkup(Kind, Page, Start, End, color, thickness, opacity, Ends, Head, HeadSize);
    }

    public PdfMarkup With(Point start, Point end)
    {
        return new PdfMarkup(Kind, Page, start, end, Color, Thickness, Opacity, Ends, Head, HeadSize);
    }

    public PdfMarkup With(ArrowEnds ends, ArrowHead head, double headSize)
    {
        return new PdfMarkup(Kind, Page, Start, End, Color, Thickness, Opacity, ends, head, headSize);
    }

    public PdfMarkup With(Vector delta)
    {
        return With(
            new Point(Start.X + delta.X, Start.Y + delta.Y),
            new Point(End.X + delta.X, End.Y + delta.Y));
    }

    public PdfMarkup With(MarkupHandle handle, Vector delta, Size pageSize)
    {
        var seed = MarkupSession.HandlePoint(this, handle);
        return With(handle, new Point(seed.X + delta.X, seed.Y + delta.Y), pageSize);
    }

    internal bool HasHandle(MarkupHandle handle)
    {
        if (UsesLineBody)
        {
            return handle is MarkupHandle.Start or MarkupHandle.End;
        }

        return handle is MarkupHandle.North
            or MarkupHandle.East
            or MarkupHandle.South
            or MarkupHandle.West
            or MarkupHandle.NorthEast
            or MarkupHandle.NorthWest
            or MarkupHandle.SouthEast
            or MarkupHandle.SouthWest;
    }

    private PdfMarkup With(MarkupHandle handle, Point pagePoint, Size pageSize)
    {
        if (UsesLineBody)
        {
            var point = PagePoint.Clamp(pagePoint, pageSize);
            return handle == MarkupHandle.Start ? With(point, End) : With(Start, point);
        }

        var resized = RectResize.Apply(new Rect(Start, End), ToEdge(handle), pagePoint, pageSize, MarkupSession.MinimumSize);
        return With(resized.TopLeft, resized.BottomRight);
    }

    private static RectResize.Edge ToEdge(MarkupHandle handle)
    {
        return handle switch
        {
            MarkupHandle.North => RectResize.Edge.North,
            MarkupHandle.NorthEast => RectResize.Edge.NorthEast,
            MarkupHandle.East => RectResize.Edge.East,
            MarkupHandle.SouthEast => RectResize.Edge.SouthEast,
            MarkupHandle.South => RectResize.Edge.South,
            MarkupHandle.SouthWest => RectResize.Edge.SouthWest,
            MarkupHandle.West => RectResize.Edge.West,
            MarkupHandle.NorthWest => RectResize.Edge.NorthWest,
            _ => throw new ArgumentOutOfRangeException(nameof(handle)),
        };
    }

    internal static bool IsThickness(double thickness)
    {
        return !double.IsNaN(thickness) && !double.IsInfinity(thickness) && thickness > 0;
    }

    internal static bool IsOpacity(double opacity)
    {
        return !double.IsNaN(opacity) && !double.IsInfinity(opacity) && opacity >= MinimumOpacity && opacity <= MaximumOpacity;
    }
}
