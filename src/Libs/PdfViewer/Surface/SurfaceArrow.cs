using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class SurfaceArrow
{
    internal static void Draw(DrawingContext context, Pen pen, Point start, Point end, double headLength)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(pen);
        context.DrawLine(pen, start, end);
        var direction = end - start;
        if (direction.Length < 1)
        {
            return;
        }

        direction.Normalize();
        var normal = new Vector(-direction.Y, direction.X);
        var back = end - (direction * headLength);
        var left = back + (normal * (headLength / 2));
        var right = back - (normal * (headLength / 2));
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(end, true, true);
            figure.LineTo(left, true, false);
            figure.LineTo(right, true, false);
        }

        geometry.Freeze();
        context.DrawGeometry(pen.Brush, null, geometry);
    }
}
