using System.Windows;

namespace PdfViewer;

internal static class PagePoint
{
    public static Point Clamp(Point pagePoint, Size pageSize)
    {
        return new Point(Clamp(pagePoint.X, 0, pageSize.Width), Clamp(pagePoint.Y, 0, pageSize.Height));
    }

    private static double Clamp(double value, double min, double max)
    {
        return Math.Clamp(value, min, max);
    }
}
