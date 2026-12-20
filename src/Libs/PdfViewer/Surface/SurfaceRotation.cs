using System.Windows;

namespace PdfViewer;

internal static class SurfaceRotation
{
    internal static Point Center(Rect bounds)
    {
        return new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    }

    internal static Point Rotate(Point point, Point center, double degrees)
    {
        if (degrees == 0)
        {
            return point;
        }

        var radians = degrees * Math.PI / 180;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        var dx = point.X - center.X;
        var dy = point.Y - center.Y;
        return new Point(
            center.X + (dx * cos) - (dy * sin),
            center.Y + (dx * sin) + (dy * cos));
    }

    internal static Point Unrotate(Point point, Point center, double degrees)
    {
        return Rotate(point, center, -degrees);
    }

    internal static double AngleTo(Point center, Point point)
    {
        return Math.Atan2(point.X - center.X, center.Y - point.Y) * 180 / Math.PI;
    }

    internal static Rect Resize(Rect bounds, double degrees, SurfaceCorner corner, Point point)
    {
        var center = Center(bounds);
        var local = Unrotate(point, center, degrees);
        var next = SurfaceHandle.Drag(bounds, corner, local);
        if (degrees == 0)
        {
            return next;
        }

        var opposite = Opposite(bounds, corner);
        var oppositePage = Rotate(opposite, center, degrees);
        var oppositeAfter = Rotate(opposite, Center(next), degrees);
        return Rect.Offset(next, oppositePage - oppositeAfter);
    }

    private static Point Opposite(Rect bounds, SurfaceCorner corner)
    {
        return corner switch
        {
            SurfaceCorner.NorthWest => bounds.BottomRight,
            SurfaceCorner.NorthEast => bounds.BottomLeft,
            SurfaceCorner.SouthWest => bounds.TopRight,
            _ => bounds.TopLeft
        };
    }
}
