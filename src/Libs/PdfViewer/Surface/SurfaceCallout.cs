using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceCallout
{
    public static Color FallbackBorder => SurfaceStroke.FallbackColor;

    public static Color FallbackText => Colors.Black;

    public static Color FallbackFill => Colors.Transparent;

    public const double FallbackFillOpacity = 0;

    public const double FallbackThickness = SurfaceStroke.FallbackThickness;

    public const double MinimumOpacity = 0;

    public const double MaximumOpacity = 100;

    public SurfaceCallout(Color border, Color text, Color fill, double fillOpacity)
        : this(border, text, fill, fillOpacity, FallbackThickness)
    {
    }

    public SurfaceCallout(Color border, Color text, Color fill, double fillOpacity, double thickness)
    {
        if (!IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
        }

        if (!SurfaceStroke.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        Border = border;
        Text = text;
        Fill = fill;
        FillOpacity = fillOpacity;
        Thickness = thickness;
    }

    public Color Border { get; }

    public Color Text { get; }

    public Color Fill { get; }

    public double FillOpacity { get; }

    public double Thickness { get; }

    public static bool IsOpacity(double opacity)
    {
        return double.IsFinite(opacity) && opacity >= MinimumOpacity && opacity <= MaximumOpacity;
    }

    public static SurfaceCallout Fallback { get; } = new(FallbackBorder, FallbackText, FallbackFill, FallbackFillOpacity, FallbackThickness);

    public SurfaceCallout WithBorder(Color border)
    {
        return new SurfaceCallout(border, Text, Fill, FillOpacity, Thickness);
    }

    public SurfaceCallout WithText(Color text)
    {
        return new SurfaceCallout(Border, text, Fill, FillOpacity, Thickness);
    }

    public SurfaceCallout WithFill(Color fill, double fillOpacity)
    {
        return new SurfaceCallout(Border, Text, fill, fillOpacity, Thickness);
    }

    public SurfaceCallout WithThickness(double thickness)
    {
        return new SurfaceCallout(Border, Text, Fill, FillOpacity, thickness);
    }
}
