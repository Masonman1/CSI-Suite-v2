using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal readonly record struct CalloutGrip(MarkupHandle Handle, int Leader)
{
    public static CalloutGrip Box(MarkupHandle handle)
    {
        return new CalloutGrip(handle, -1);
    }

    public static CalloutGrip Tip(int index)
    {
        return new CalloutGrip(MarkupHandle.End, index);
    }

    public bool IsTip => Leader >= 0;
}

internal sealed class CalloutMarkup
{
    public CalloutMarkup(
        int page,
        Point start,
        Point end,
        string text,
        double fontSize,
        Color color,
        double thickness,
        double opacity,
        ArrowEnds ends,
        ArrowHead head,
        double headSize,
        IReadOnlyList<Point> leaders)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(leaders);
        if (!TextMarkup.IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!PdfMarkup.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (!ArrowEnd.IsSize(headSize))
        {
            throw new ArgumentOutOfRangeException(nameof(headSize));
        }

        Page = page;
        Start = start;
        End = end;
        Text = text;
        FontSize = fontSize;
        Color = color;
        Thickness = thickness;
        Opacity = opacity;
        Ends = ends;
        Head = head;
        HeadSize = headSize;
        Leaders = leaders.ToArray();
    }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public string Text { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public double Thickness { get; }

    public double Opacity { get; }

    public ArrowEnds Ends { get; }

    public ArrowHead Head { get; }

    public double HeadSize { get; }

    public IReadOnlyList<Point> Leaders { get; }

    public CalloutMarkup With(Color color, double thickness, double opacity)
    {
        return Copy(color: color, thickness: thickness, opacity: opacity, leaders: Leaders);
    }

    public CalloutMarkup With(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Copy(text: text, leaders: Leaders);
    }

    public CalloutMarkup With(double fontSize)
    {
        return Copy(fontSize: fontSize, leaders: Leaders);
    }

    public CalloutMarkup With(ArrowEnds ends, ArrowHead head, double headSize)
    {
        return Copy(ends: ends, head: head, headSize: headSize, leaders: Leaders);
    }

    public CalloutMarkup With(Vector delta)
    {
        var leaders = new Point[Leaders.Count];
        for (var index = 0; index < Leaders.Count; index++)
        {
            leaders[index] = new Point(Leaders[index].X + delta.X, Leaders[index].Y + delta.Y);
        }

        return Copy(
            start: new Point(Start.X + delta.X, Start.Y + delta.Y),
            end: new Point(End.X + delta.X, End.Y + delta.Y),
            leaders: leaders);
    }

    public CalloutMarkup With(CalloutGrip grip, Vector delta, Size pageSize)
    {
        if (grip.IsTip)
        {
            if (grip.Leader >= Leaders.Count)
            {
                return this;
            }

            var seed = Leaders[grip.Leader];
            var tip = PagePoint.Clamp(new Point(seed.X + delta.X, seed.Y + delta.Y), pageSize);
            var leaders = Leaders.ToArray();
            leaders[grip.Leader] = tip;
            return Copy(leaders: leaders);
        }

        if (!HasBoxHandle(grip.Handle))
        {
            return this;
        }

        var probe = CalloutLayout.Box(this);
        var origin = MarkupSession.HandlePoint(probe, grip.Handle);
        var resized = RectResize.Apply(
            new Rect(Start, End),
            ToEdge(grip.Handle),
            new Point(origin.X + delta.X, origin.Y + delta.Y),
            pageSize,
            MarkupSession.MinimumSize);
        return Copy(start: resized.TopLeft, end: resized.BottomRight, leaders: Leaders);
    }

    public CalloutMarkup WithTip(Point tip)
    {
        var leaders = new Point[Leaders.Count + 1];
        for (var index = 0; index < Leaders.Count; index++)
        {
            leaders[index] = Leaders[index];
        }

        leaders[Leaders.Count] = tip;
        return Copy(leaders: leaders);
    }

    internal bool HasGrip(CalloutGrip grip)
    {
        if (grip.IsTip)
        {
            return grip.Leader >= 0 && grip.Leader < Leaders.Count;
        }

        return HasBoxHandle(grip.Handle);
    }

    private CalloutMarkup Copy(
        Point? start = null,
        Point? end = null,
        string? text = null,
        double? fontSize = null,
        Color? color = null,
        double? thickness = null,
        double? opacity = null,
        ArrowEnds? ends = null,
        ArrowHead? head = null,
        double? headSize = null,
        IReadOnlyList<Point>? leaders = null)
    {
        return new CalloutMarkup(
            Page,
            start ?? Start,
            end ?? End,
            text ?? Text,
            fontSize ?? FontSize,
            color ?? Color,
            thickness ?? Thickness,
            opacity ?? Opacity,
            ends ?? Ends,
            head ?? Head,
            headSize ?? HeadSize,
            leaders ?? Leaders);
    }

    private static bool HasBoxHandle(MarkupHandle handle)
    {
        return handle is MarkupHandle.North
            or MarkupHandle.East
            or MarkupHandle.South
            or MarkupHandle.West
            or MarkupHandle.NorthEast
            or MarkupHandle.NorthWest
            or MarkupHandle.SouthEast
            or MarkupHandle.SouthWest;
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
}
