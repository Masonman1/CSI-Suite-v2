using System.Windows;

namespace PdfViewer;

internal static class BandOffset
{
    private const double Center = 0.5;

    internal static Rect Apply(Rect band, double fraction)
    {
        var shift = (fraction - Center) * band.Height;
        return Rect.Offset(band, new Vector(0, shift));
    }
}
