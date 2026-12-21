using System.Windows;

namespace PdfViewer;

internal static class BandOffset
{
    private const double OffsetFraction = 0.74;
    private const double Center = 0.5;

    internal static Rect Apply(Rect band)
    {
        var shift = (OffsetFraction - Center) * band.Height;
        return Rect.Offset(band, new Vector(0, shift));
    }
}
