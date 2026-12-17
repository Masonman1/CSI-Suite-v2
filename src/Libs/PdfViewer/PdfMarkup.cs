using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal enum MarkupKind
{
    Line,
    Rectangle,
    Arrow,
    Highlight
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
        double headSize = ArrowEnd.DefaultSize,
        IReadOnlyList<Rect>? glyphs = null,
        bool freeLine = false,
        Point freeStart = default,
        Point freeEnd = default)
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
        Glyphs = Copy(glyphs);
        FreeLine = freeLine;
        FreeStart = freeStart;
        FreeEnd = freeEnd;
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

    public IReadOnlyList<Rect> Glyphs { get; }

    public bool FreeLine { get; }

    public Point FreeStart { get; }

    public Point FreeEnd { get; }

    internal bool UsesLineBody => Kind is MarkupKind.Line or MarkupKind.Arrow;

    public PdfMarkup With(Color color, double thickness, double opacity)
    {
        return new PdfMarkup(Kind, Page, Start, End, color, thickness, opacity, Ends, Head, HeadSize, Glyphs, FreeLine, FreeStart, FreeEnd);
    }

    public PdfMarkup With(Point start, Point end)
    {
        var origin = new Rect(Start, End);
        var next = new Rect(start, end);
        return new PdfMarkup(
            Kind,
            Page,
            start,
            end,
            Color,
            Thickness,
            Opacity,
            Ends,
            Head,
            HeadSize,
            MapGlyphs(origin, next),
            FreeLine,
            FreeLine ? MapPoint(FreeStart, origin, next) : FreeStart,
            FreeLine ? MapPoint(FreeEnd, origin, next) : FreeEnd);
    }

    public PdfMarkup With(ArrowEnds ends, ArrowHead head, double headSize)
    {
        return new PdfMarkup(Kind, Page, Start, End, Color, Thickness, Opacity, ends, head, headSize, Glyphs, FreeLine, FreeStart, FreeEnd);
    }

    internal PdfMarkup WithFreeLine(Point freeStart, Point freeEnd)
    {
        return new PdfMarkup(Kind, Page, Start, End, Color, Thickness, Opacity, Ends, Head, HeadSize, Array.Empty<Rect>(), true, freeStart, freeEnd);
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

        var resized = RectResize.Apply(new Rect(Start, End), RectResize.ToEdge(handle), pagePoint, pageSize, MarkupSession.MinimumSize);
        return With(resized.TopLeft, resized.BottomRight);
    }

    private IReadOnlyList<Rect> MapGlyphs(Rect origin, Rect next)
    {
        if (Glyphs.Count == 0)
        {
            return Glyphs;
        }

        var mapped = new Rect[Glyphs.Count];
        for (var index = 0; index < Glyphs.Count; index++)
        {
            var glyph = Glyphs[index];
            var left = MapAxis(glyph.Left, origin.Left, origin.Width, next.Left, next.Width);
            var top = MapAxis(glyph.Top, origin.Top, origin.Height, next.Top, next.Height);
            var right = MapAxis(glyph.Right, origin.Left, origin.Width, next.Left, next.Width);
            var bottom = MapAxis(glyph.Bottom, origin.Top, origin.Height, next.Top, next.Height);
            mapped[index] = new Rect(new Point(left, top), new Point(right, bottom));
        }

        return mapped;
    }

    private static Point MapPoint(Point point, Rect origin, Rect next)
    {
        return new Point(
            MapAxis(point.X, origin.Left, origin.Width, next.Left, next.Width),
            MapAxis(point.Y, origin.Top, origin.Height, next.Top, next.Height));
    }

    private static double MapAxis(double value, double origin, double span, double next, double nextSpan)
    {
        if (span < MarkupSession.MinimumSize)
        {
            return value + (next - origin);
        }

        return next + ((value - origin) * (nextSpan / span));
    }

    private static IReadOnlyList<Rect> Copy(IReadOnlyList<Rect>? glyphs)
    {
        if (glyphs is null || glyphs.Count == 0)
        {
            return Array.Empty<Rect>();
        }

        var copy = new Rect[glyphs.Count];
        for (var index = 0; index < glyphs.Count; index++)
        {
            copy[index] = glyphs[index];
        }

        return copy;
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
