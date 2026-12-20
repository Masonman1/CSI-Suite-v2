using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal enum SurfaceCorner
{
    NorthWest,
    NorthEast,
    SouthWest,
    SouthEast
}

internal static class SurfaceHandle
{
    internal const double MinimumSize = 1;

    private const double Size = 8;
    private const double RotateOffset = 16;

    internal static bool HasMinimumSize(Point origin, Point point)
    {
        var bounds = new Rect(origin, point);
        return bounds.Width >= MinimumSize && bounds.Height >= MinimumSize;
    }

    internal static bool Contains(Point center, Point point)
    {
        return Square(center).Contains(point);
    }

    internal static Point RotateCenter(Rect box)
    {
        return new Point(box.Left + (box.Width / 2), box.Top - RotateOffset);
    }

    internal static bool TryCorner(Rect box, Point point, out SurfaceCorner corner)
    {
        if (Contains(box.TopLeft, point))
        {
            corner = SurfaceCorner.NorthWest;
            return true;
        }

        if (Contains(box.TopRight, point))
        {
            corner = SurfaceCorner.NorthEast;
            return true;
        }

        if (Contains(box.BottomLeft, point))
        {
            corner = SurfaceCorner.SouthWest;
            return true;
        }

        if (Contains(box.BottomRight, point))
        {
            corner = SurfaceCorner.SouthEast;
            return true;
        }

        corner = default;
        return false;
    }

    internal static Rect Drag(Rect box, SurfaceCorner corner, Point point)
    {
        var left = box.Left;
        var right = box.Right;
        var top = box.Top;
        var bottom = box.Bottom;
        var minimum = MinimumSize;
        switch (corner)
        {
            case SurfaceCorner.NorthWest:
                left = Math.Min(point.X, right - minimum);
                top = Math.Min(point.Y, bottom - minimum);
                break;
            case SurfaceCorner.NorthEast:
                right = Math.Max(point.X, left + minimum);
                top = Math.Min(point.Y, bottom - minimum);
                break;
            case SurfaceCorner.SouthWest:
                left = Math.Min(point.X, right - minimum);
                bottom = Math.Max(point.Y, top + minimum);
                break;
            case SurfaceCorner.SouthEast:
                right = Math.Max(point.X, left + minimum);
                bottom = Math.Max(point.Y, top + minimum);
                break;
        }

        return new Rect(left, top, right - left, bottom - top);
    }

    internal static void Draw(DrawingContext context, Pen stroke, Point center)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(stroke);
        context.DrawRectangle(Brushes.White, stroke, Square(center));
    }

    internal static void DrawCorners(DrawingContext context, Pen stroke, Rect box)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(stroke);
        Draw(context, stroke, box.TopLeft);
        Draw(context, stroke, box.TopRight);
        Draw(context, stroke, box.BottomLeft);
        Draw(context, stroke, box.BottomRight);
    }

    private static Rect Square(Point center)
    {
        var half = Size / 2;
        return new Rect(center.X - half, center.Y - half, Size, Size);
    }
}
