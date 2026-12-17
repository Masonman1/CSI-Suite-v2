using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class CloudFigure
{
    internal const double ScallopLength = 16;

    internal static void Draw(DrawingContext drawingContext, CloudMarkup markup, Pen pen)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(pen);
        var geometry = Geometry(markup);
        if (geometry is null)
        {
            return;
        }

        drawingContext.DrawGeometry(null, pen, geometry);
    }

    internal static bool TryCrest(CloudMarkup markup, out Point crest)
    {
        ArgumentNullException.ThrowIfNull(markup);
        crest = default;
        foreach (var scallop in Build(CloudLayout.Outline(markup)))
        {
            crest = scallop.Crest;
            return true;
        }

        return false;
    }

    private static StreamGeometry? Geometry(CloudMarkup markup)
    {
        var scallops = Build(CloudLayout.Outline(markup));
        if (scallops.Count == 0)
        {
            return null;
        }

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(scallops[0].From, false, false);
            foreach (var scallop in scallops)
            {
                context.QuadraticBezierTo(scallop.Control, scallop.To, true, true);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static List<Scallop> Build(IReadOnlyList<Point> outline)
    {
        var scallops = new List<Scallop>();
        if (outline.Count < 2)
        {
            return scallops;
        }

        var area = 0.0;
        for (var index = 0; index < outline.Count; index++)
        {
            var next = outline[(index + 1) % outline.Count];
            area += (outline[index].X * next.Y) - (next.X * outline[index].Y);
        }

        for (var index = 0; index < outline.Count; index++)
        {
            AddEdge(scallops, outline[index], outline[(index + 1) % outline.Count], area >= 0);
        }

        return scallops;
    }

    private static void AddEdge(List<Scallop> scallops, Point start, Point end, bool positive)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < MarkupSession.MinimumSize)
        {
            return;
        }

        var count = Math.Max(1, (int)Math.Round(length / ScallopLength));
        var chord = length / count;
        var ux = dx / length;
        var uy = dy / length;
        var outwardX = positive ? uy : -uy;
        var outwardY = positive ? -ux : ux;
        for (var index = 1; index <= count; index++)
        {
            var from = new Point(start.X + (ux * chord * (index - 1)), start.Y + (uy * chord * (index - 1)));
            var to = new Point(start.X + (ux * chord * index), start.Y + (uy * chord * index));
            var mid = new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2);
            var crest = new Point(mid.X + (outwardX * chord / 2), mid.Y + (outwardY * chord / 2));
            var control = new Point((2 * crest.X) - mid.X, (2 * crest.Y) - mid.Y);
            scallops.Add(new Scallop(from, crest, to, control));
        }
    }

    private readonly record struct Scallop(Point From, Point Crest, Point To, Point Control);
}
