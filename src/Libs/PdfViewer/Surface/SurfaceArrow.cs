using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class SurfaceArrow
{
    internal const double HeadLength = 10;

    internal static void Draw(DrawingContext context, Pen pen, Point start, Point end)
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
        var back = end - (direction * HeadLength);
        var left = back + (normal * (HeadLength / 2));
        var right = back - (normal * (HeadLength / 2));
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
