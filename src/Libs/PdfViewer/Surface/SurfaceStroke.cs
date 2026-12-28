using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceStroke
{
    public const double FallbackThickness = 3;

    public const double FallbackFillOpacity = 0;

    public const double FallbackScallop = 12;

    public const double MinimumScallop = 4;

    public const double MaximumScallop = 36;

    public const double FallbackArrowSize = 10;

    public const bool FallbackInvert = false;

    public const bool FallbackRectangle = false;

    public static Color FallbackColor => Colors.Red;

    public static Color FallbackFill => Colors.Transparent;

    public SurfaceStroke(Color color, double thickness)
        : this(color, thickness, FallbackFill, FallbackFillOpacity, FallbackScallop, FallbackArrowSize, FallbackInvert)
    {
    }

    public SurfaceStroke(Color color, double thickness, Color fill, double fillOpacity)
        : this(color, thickness, fill, fillOpacity, FallbackScallop, FallbackArrowSize, FallbackInvert)
    {
    }

    public SurfaceStroke(Color color, double thickness, Color fill, double fillOpacity, double scallop)
        : this(color, thickness, fill, fillOpacity, scallop, FallbackArrowSize, FallbackInvert)
    {
    }

    public SurfaceStroke(
        Color color,
        double thickness,
        Color fill,
        double fillOpacity,
        double scallop,
        double arrowSize,
        bool invert,
        bool rectangle = FallbackRectangle)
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

        if (!IsArrowSize(arrowSize))
        {
            throw new ArgumentOutOfRangeException(nameof(arrowSize));
        }

        Color = color;
        Thickness = thickness;
        Fill = fill;
        FillOpacity = fillOpacity;
        Scallop = scallop;
        ArrowSize = arrowSize;
        Invert = invert;
        Rectangle = rectangle;
    }

    public Color Color { get; }

    public double Thickness { get; }

    public Color Fill { get; }

    public double FillOpacity { get; }

    public double Scallop { get; }

    public double ArrowSize { get; }

    public bool Invert { get; }

    public bool Rectangle { get; }

    public static bool IsThickness(double thickness)
    {
        return double.IsFinite(thickness) && thickness > 0;
    }

    public static bool IsScallop(double scallop)
    {
        return double.IsFinite(scallop) && scallop >= MinimumScallop && scallop <= MaximumScallop;
    }

    public static bool IsArrowSize(double arrowSize)
    {
        return double.IsFinite(arrowSize) && arrowSize > 0;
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
