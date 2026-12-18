using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class SurfaceHandle
{
    private const double Size = 8;

    internal static bool Contains(Point center, Point point)
    {
        return Square(center).Contains(point);
    }

    internal static void Draw(DrawingContext context, Pen stroke, Point center)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(stroke);
        context.DrawRectangle(Brushes.White, stroke, Square(center));
    }

    private static Rect Square(Point center)
    {
        var half = Size / 2;
        return new Rect(center.X - half, center.Y - half, Size, Size);
    }
}
