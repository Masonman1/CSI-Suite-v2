using System.Windows;

namespace PdfViewer;

internal static class CloudLayout
{
    internal static PdfMarkup BoundsMarkup(CloudMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return new PdfMarkup(
            MarkupKind.Rectangle,
            markup.Page,
            markup.Start,
            markup.End,
            markup.Color,
            markup.Thickness,
            markup.Opacity);
    }

    internal static IReadOnlyList<Point> Outline(CloudMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (markup.Shape == CloudShape.Freeform)
        {
            return markup.Points;
        }

        return new[]
        {
            markup.Start,
            new Point(markup.End.X, markup.Start.Y),
            markup.End,
            new Point(markup.Start.X, markup.End.Y),
        };
    }

    internal static bool Hits(CloudMarkup markup, Point pagePoint)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (markup.Shape == CloudShape.Rectangular)
        {
            return MarkupSession.Hits(BoundsMarkup(markup), pagePoint);
        }

        if (Contains(markup.Points, pagePoint))
        {
            return true;
        }

        for (var index = 0; index < markup.Points.Count; index++)
        {
            var next = markup.Points[(index + 1) % markup.Points.Count];
            if (MarkupSession.Hits(Line(markup, markup.Points[index], next), pagePoint))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool Hits(CloudMarkup markup, Rect pageRect)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (pageRect.Width < 0 || pageRect.Height < 0)
        {
            return false;
        }

        if (markup.Shape == CloudShape.Rectangular)
        {
            return MarkupSession.Hits(BoundsMarkup(markup), pageRect);
        }

        for (var index = 0; index < markup.Points.Count; index++)
        {
            var next = markup.Points[(index + 1) % markup.Points.Count];
            if (MarkupSession.Hits(Line(markup, markup.Points[index], next), pageRect))
            {
                return true;
            }
        }

        return Contains(markup.Points, pageRect.TopLeft)
            || Contains(markup.Points, pageRect.TopRight)
            || Contains(markup.Points, pageRect.BottomRight)
            || Contains(markup.Points, pageRect.BottomLeft);
    }

    internal static bool TryHitHandle(CloudMarkup markup, Point pagePoint, double handleSize, out MarkupHandle handle)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return MarkupSession.TryHitHandle(BoundsMarkup(markup), pagePoint, handleSize, out handle);
    }

    internal static void VisitHandles(CloudMarkup markup, Action<MarkupHandle, Point> visit)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(visit);
        MarkupSession.VisitHandles(BoundsMarkup(markup), visit);
    }

    private static PdfMarkup Line(CloudMarkup markup, Point start, Point end)
    {
        return new PdfMarkup(
            MarkupKind.Line,
            markup.Page,
            start,
            end,
            markup.Color,
            markup.Thickness,
            markup.Opacity);
    }

    private static bool Contains(IReadOnlyList<Point> points, Point point)
    {
        var inside = false;
        for (int index = 0, previous = points.Count - 1; index < points.Count; previous = index++)
        {
            var start = points[index];
            var end = points[previous];
            if ((start.Y > point.Y) != (end.Y > point.Y)
                && point.X < ((end.X - start.X) * (point.Y - start.Y) / (end.Y - start.Y)) + start.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }
}
