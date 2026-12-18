using System.Windows;

namespace PdfViewer;

internal static class SurfaceSegment
{
    internal static bool Hits(Point start, Point end, Point point, double tolerance)
    {
        var segment = end - start;
        var closest = start;
        if (segment.LengthSquared > 0)
        {
            var t = Math.Clamp(Vector.Multiply(point - start, segment) / segment.LengthSquared, 0, 1);
            closest = start + (segment * t);
        }

        return (point - closest).Length <= tolerance;
    }
}
