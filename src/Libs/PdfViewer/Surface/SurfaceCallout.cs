using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceCallout
{
    public static Color FallbackBorder => SurfaceStroke.FallbackColor;

    public static Color FallbackText => Colors.Black;

    public static Color FallbackFill => Colors.Transparent;

    public const double FallbackFillOpacity = 0;

    public const double MinimumOpacity = 0;

    public const double MaximumOpacity = 100;

    public SurfaceCallout(Color border, Color text, Color fill, double fillOpacity)
    {
        if (!IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
        }

        Border = border;
        Text = text;
        Fill = fill;
        FillOpacity = fillOpacity;
    }

    public Color Border { get; }

    public Color Text { get; }

    public Color Fill { get; }

    public double FillOpacity { get; }

    public static bool IsOpacity(double opacity)
    {
        return double.IsFinite(opacity) && opacity >= MinimumOpacity && opacity <= MaximumOpacity;
    }

    public static SurfaceCallout Fallback { get; } = new(FallbackBorder, FallbackText, FallbackFill, FallbackFillOpacity);

    public SurfaceCallout WithBorder(Color border)
    {
        return new SurfaceCallout(border, Text, Fill, FillOpacity);
    }

    public SurfaceCallout WithText(Color text)
    {
        return new SurfaceCallout(Border, text, Fill, FillOpacity);
    }

    public SurfaceCallout WithFill(Color fill, double fillOpacity)
    {
        return new SurfaceCallout(Border, Text, fill, fillOpacity);
    }
}
