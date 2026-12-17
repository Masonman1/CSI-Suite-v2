using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

public enum CloudShape
{
    Rectangular,
    Freeform
}

internal sealed class CloudMarkup
{
    public CloudMarkup(
        int page,
        CloudShape shape,
        Point start,
        Point end,
        IReadOnlyList<Point> points,
        Color color,
        double thickness,
        double opacity)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!Enum.IsDefined(shape))
        {
            throw new ArgumentOutOfRangeException(nameof(shape));
        }

        ArgumentNullException.ThrowIfNull(points);
        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!PdfMarkup.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (shape == CloudShape.Freeform && points.Count < 2)
        {
            throw new ArgumentException("A freeform cloud needs an outline.", nameof(points));
        }

        Page = page;
        Shape = shape;
        Start = start;
        End = end;
        Color = color;
        Thickness = thickness;
        Opacity = opacity;
        Points = shape == CloudShape.Freeform ? points.ToArray() : Array.Empty<Point>();
    }

    public int Page { get; }

    public CloudShape Shape { get; }

    public Point Start { get; }

    public Point End { get; }

    public Color Color { get; }

    public double Thickness { get; }

    public double Opacity { get; }

    public IReadOnlyList<Point> Points { get; }

    public static CloudMarkup Rectangular(int page, Point start, Point end, Color color, double thickness, double opacity)
    {
        return new CloudMarkup(
            page,
            CloudShape.Rectangular,
            new Point(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
            new Point(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y)),
            Array.Empty<Point>(),
            color,
            thickness,
            opacity);
    }

    public static CloudMarkup Freeform(int page, IReadOnlyList<Point> points, Color color, double thickness, double opacity)
    {
        ArgumentNullException.ThrowIfNull(points);
        Bounds(points, out var start, out var end);
        return new CloudMarkup(page, CloudShape.Freeform, start, end, points, color, thickness, opacity);
    }

    public CloudMarkup With(Color color, double thickness, double opacity)
    {
        return Copy(color: color, thickness: thickness, opacity: opacity);
    }

    public CloudMarkup With(CloudShape shape)
    {
        if (shape == Shape)
        {
            return this;
        }

        if (shape == CloudShape.Freeform)
        {
            return Copy(
                shape: CloudShape.Freeform,
                points: new[]
                {
                    Start,
                    new Point(End.X, Start.Y),
                    End,
                    new Point(Start.X, End.Y),
                });
        }

        return Copy(shape: CloudShape.Rectangular, start: Start, end: End, points: Array.Empty<Point>());
    }

    public CloudMarkup With(Vector delta)
    {
        var points = new Point[Points.Count];
        for (var index = 0; index < Points.Count; index++)
        {
            points[index] = new Point(Points[index].X + delta.X, Points[index].Y + delta.Y);
        }

        return Copy(
            start: new Point(Start.X + delta.X, Start.Y + delta.Y),
            end: new Point(End.X + delta.X, End.Y + delta.Y),
            points: points);
    }

    public CloudMarkup With(MarkupHandle handle, Vector delta, Size pageSize)
    {
        if (!HasHandle(handle))
        {
            return this;
        }

        var probe = CloudLayout.BoundsMarkup(this);
        var origin = MarkupSession.HandlePoint(probe, handle);
        var resized = RectResize.Apply(
            new Rect(Start, End),
            RectResize.ToEdge(handle),
            new Point(origin.X + delta.X, origin.Y + delta.Y),
            pageSize,
            MarkupSession.MinimumSize);
        if (Shape == CloudShape.Rectangular)
        {
            return Copy(start: resized.TopLeft, end: resized.BottomRight);
        }

        return Copy(start: resized.TopLeft, end: resized.BottomRight, points: Scale(Points, new Rect(Start, End), resized));
    }

    internal bool HasHandle(MarkupHandle handle)
    {
        return CloudLayout.BoundsMarkup(this).HasHandle(handle);
    }

    private CloudMarkup Copy(
        CloudShape? shape = null,
        Point? start = null,
        Point? end = null,
        IReadOnlyList<Point>? points = null,
        Color? color = null,
        double? thickness = null,
        double? opacity = null)
    {
        return new CloudMarkup(
            Page,
            shape ?? Shape,
            start ?? Start,
            end ?? End,
            points ?? Points,
            color ?? Color,
            thickness ?? Thickness,
            opacity ?? Opacity);
    }

    private static void Bounds(IReadOnlyList<Point> points, out Point start, out Point end)
    {
        var minX = points[0].X;
        var minY = points[0].Y;
        var maxX = minX;
        var maxY = minY;
        for (var index = 1; index < points.Count; index++)
        {
            minX = Math.Min(minX, points[index].X);
            minY = Math.Min(minY, points[index].Y);
            maxX = Math.Max(maxX, points[index].X);
            maxY = Math.Max(maxY, points[index].Y);
        }

        start = new Point(minX, minY);
        end = new Point(maxX, maxY);
    }

    private static Point[] Scale(IReadOnlyList<Point> points, Rect from, Rect to)
    {
        var scaled = new Point[points.Count];
        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            var x = from.Width <= 0 ? to.Left : to.Left + ((point.X - from.Left) / from.Width * to.Width);
            var y = from.Height <= 0 ? to.Top : to.Top + ((point.Y - from.Top) / from.Height * to.Height);
            scaled[index] = new Point(x, y);
        }

        return scaled;
    }
}
