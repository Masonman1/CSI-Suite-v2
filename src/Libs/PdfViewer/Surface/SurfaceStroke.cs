using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceStroke
{
    public const double FallbackThickness = 3;

    public const double FallbackFillOpacity = 0;

    public const double FallbackScallop = 12;

    public const double MinimumScallop = 4;

    public const double MaximumScallop = 36;

    public static Color FallbackColor => Colors.Red;

    public static Color FallbackFill => Colors.Transparent;

    public SurfaceStroke(Color color, double thickness)
        : this(color, thickness, FallbackFill, FallbackFillOpacity, FallbackScallop)
    {
    }

    public SurfaceStroke(Color color, double thickness, Color fill, double fillOpacity)
        : this(color, thickness, fill, fillOpacity, FallbackScallop)
    {
    }

    public SurfaceStroke(Color color, double thickness, Color fill, double fillOpacity, double scallop)
    {
        if (!IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!SurfaceCallout.IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
        }

        if (!IsScallop(scallop))
        {
            throw new ArgumentOutOfRangeException(nameof(scallop));
        }

        Color = color;
        Thickness = thickness;
        Fill = fill;
        FillOpacity = fillOpacity;
        Scallop = scallop;
    }

    public Color Color { get; }

    public double Thickness { get; }

    public Color Fill { get; }

    public double FillOpacity { get; }

    public double Scallop { get; }

    public static bool IsThickness(double thickness)
    {
        return double.IsFinite(thickness) && thickness > 0;
    }

    public static bool IsScallop(double scallop)
    {
        return double.IsFinite(scallop) && scallop >= MinimumScallop && scallop <= MaximumScallop;
    }

    public Pen CreatePen()
    {
        var brush = new SolidColorBrush(Color);
        brush.Freeze();
        var pen = new Pen(brush, Thickness);
        pen.Freeze();
        return pen;
    }
}
