using System.Windows;

namespace PdfViewer;

internal static class SurfaceAlignment
{
    internal static HorizontalAlignment ReadHorizontal(string? stored)
    {
        if (stored is not null
            && Enum.TryParse(stored, ignoreCase: true, out HorizontalAlignment alignment)
            && SurfaceText.IsHorizontalAlignment(alignment))
        {
            return alignment;
        }

        return SurfaceText.FallbackHorizontalAlignment;
    }

    internal static VerticalAlignment ReadVertical(string? stored)
    {
        if (stored is not null
            && Enum.TryParse(stored, ignoreCase: true, out VerticalAlignment alignment)
            && SurfaceText.IsVerticalAlignment(alignment))
        {
            return alignment;
        }

        return SurfaceText.FallbackVerticalAlignment;
    }
}
