using System.Globalization;
using System.Windows.Media;

namespace PdfViewer;

internal static class SurfaceColor
{
    internal static bool TryRead(string stored, out Color color)
    {
        ArgumentNullException.ThrowIfNull(stored);
        color = default;
        if (stored.Length != 9 || stored[0] != '#')
        {
            return false;
        }

        if (!uint.TryParse(stored.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
        {
            return false;
        }

        color = Color.FromArgb((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
        return true;
    }
}
