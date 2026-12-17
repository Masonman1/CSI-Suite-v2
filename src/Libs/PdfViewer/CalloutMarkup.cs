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
        Color textColor,
        Color fillColor,
        double fillOpacity,
        double thickness,
        ArrowEnds ends,
        ArrowHead head,
        double headSize,
        TextStyle style,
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

        if (!style.IsValid)
        {
            throw new ArgumentException("Text style is invalid.", nameof(style));
        }

        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!PdfMarkup.IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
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
        TextColor = textColor;
        FillColor = fillColor;
        FillOpacity = fillOpacity;
        Thickness = thickness;
        Ends = ends;
        Head = head;
        HeadSize = headSize;
        Style = style;
        Leaders = leaders.ToArray();
    }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public string Text { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public Color TextColor { get; }

    public Color FillColor { get; }

    public double FillOpacity { get; }

    public double Thickness { get; }

    public ArrowEnds Ends { get; }

    public ArrowHead Head { get; }

    public double HeadSize { get; }

    public TextStyle Style { get; }

    public IReadOnlyList<Point> Leaders { get; }

    public CalloutMarkup WithBorder(Color color)
    {
        return Copy(color: color, leaders: Leaders);
    }

    public CalloutMarkup WithText(Color textColor)
    {
        return Copy(textColor: textColor, leaders: Leaders);
    }

    public CalloutMarkup WithFill(Color fillColor)
    {
        return Copy(fillColor: fillColor, leaders: Leaders);
    }

    public CalloutMarkup WithFill(double fillOpacity)
    {
        return Copy(fillOpacity: fillOpacity, leaders: Leaders);
    }

    public CalloutMarkup WithThickness(double thickness)
    {
        return Copy(thickness: thickness, leaders: Leaders);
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

    public CalloutMarkup With(TextStyle style)
    {
        return Copy(style: style, leaders: Leaders);
    }

    public CalloutMarkup With(ArrowEnds ends, ArrowHead head, double headSize)
    {
        return Copy(ends: ends, head: head, headSize: headSize, leaders: Leaders);
    }

    public CalloutMarkup With(Vector delta)
    {
        return Copy(
            start: new Point(Start.X + delta.X, Start.Y + delta.Y),
            end: new Point(End.X + delta.X, End.Y + delta.Y),
            leaders: Leaders);
    }

    public CalloutMarkup WithBox(Rect box)
    {
        return Copy(start: box.TopLeft, end: box.BottomRight, leaders: Leaders);
    }

    public CalloutMarkup WithoutLeader(int index)
    {
        if (Leaders.Count <= 1 || index < 0 || index >= Leaders.Count)
        {
            return this;
        }

        var leaders = new Point[Leaders.Count - 1];
        var target = 0;
        for (var cursor = 0; cursor < Leaders.Count; cursor++)
        {
            if (cursor == index)
            {
                continue;
            }

            leaders[target] = Leaders[cursor];
            target++;
        }

        return Copy(leaders: leaders);
    }

    public CalloutMarkup With(CalloutGrip grip, Vector delta, Size pageSize)
    {
        if (grip.IsTip)
        {
            if (grip.Leader < 0 || grip.Leader >= Leaders.Count)
            {
                return this;
            }

            var tip = Leaders[grip.Leader];
            var moved = PagePoint.Clamp(new Point(tip.X + delta.X, tip.Y + delta.Y), pageSize);
            var leaders = Leaders.ToArray();
            leaders[grip.Leader] = moved;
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
            RectResize.ToEdge(grip.Handle),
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

    public CalloutMarkup WithLeaders(IReadOnlyList<Point> leaders)
    {
        ArgumentNullException.ThrowIfNull(leaders);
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
        Color? textColor = null,
        Color? fillColor = null,
        double? fillOpacity = null,
        double? thickness = null,
        ArrowEnds? ends = null,
        ArrowHead? head = null,
        double? headSize = null,
        TextStyle? style = null,
        IReadOnlyList<Point>? leaders = null)
    {
        return new CalloutMarkup(
            Page,
            start ?? Start,
            end ?? End,
            text ?? Text,
            fontSize ?? FontSize,
            color ?? Color,
            textColor ?? TextColor,
            fillColor ?? FillColor,
            fillOpacity ?? FillOpacity,
            thickness ?? Thickness,
            ends ?? Ends,
            head ?? Head,
            headSize ?? HeadSize,
            style ?? Style,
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
}
