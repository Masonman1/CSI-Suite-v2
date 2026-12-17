namespace PdfViewer;

internal static class CapPixelsPerPoint
{
    internal const int MaxEdge = 4096;

    internal const int MaxPixels = 8_000_000;

    internal static double Zoom(double zoom, double widthDips, double heightDips)
    {
        if (!(zoom > 0) || !(widthDips > 0) || !(heightDips > 0))
        {
            return zoom > 0 ? zoom : 0;
        }

        var factor = Factor(widthDips * zoom, heightDips * zoom);
        return factor == 1d ? zoom : zoom * factor;
    }

    private static double Factor(double widthPixels, double heightPixels)
    {
        var factor = 1d;
        var edge = Math.Max(widthPixels, heightPixels);
        if (edge > MaxEdge)
        {
            factor = MaxEdge / edge;
        }

        var count = widthPixels * heightPixels;
        if (count > MaxPixels)
        {
            factor = Math.Min(factor, Math.Sqrt(MaxPixels / count));
        }

        return factor;
    }
}
