using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1903:StructuresShouldBeImmutable", Justification = "False positive: readonly struct with init-only members.")]
[SuppressMessage("NDepend", "ND1108:AvoidTransformingAnImmutableTypeIntoAMutableOne", Justification = "False positive: readonly struct did not become mutable.")]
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

    public SurfaceStroke()
    {
    }

    public SurfaceStroke(Color color, double thickness)
        : this()
    {
        Color = color;
        Thickness = thickness;
    }

    public SurfaceStroke(Color color, double thickness, Color fill, double fillOpacity)
        : this()
    {
        Color = color;
        Thickness = thickness;
        Fill = fill;
        FillOpacity = fillOpacity;
    }

    public Color Color { get; init; } = FallbackColor;

    public double Thickness
    {
        get;
        init
        {
            if (!IsThickness(value))
            {
                throw new ArgumentOutOfRangeException("thickness");
            }

            field = value;
        }
    } = FallbackThickness;

    public Color Fill { get; init; } = FallbackFill;

    public double FillOpacity
    {
        get;
        init
        {
            if (!SurfaceCallout.IsOpacity(value))
            {
                throw new ArgumentOutOfRangeException("fillOpacity");
            }

            field = value;
        }
    } = FallbackFillOpacity;

    public double Scallop
    {
        get;
        init
        {
            if (!IsScallop(value))
            {
                throw new ArgumentOutOfRangeException("scallop");
            }

            field = value;
        }
    } = FallbackScallop;

    public double ArrowSize
    {
        get;
        init
        {
            if (!IsArrowSize(value))
            {
                throw new ArgumentOutOfRangeException("arrowSize");
            }

            field = value;
        }
    } = FallbackArrowSize;

    public bool Invert { get; init; } = FallbackInvert;

    public bool Rectangle { get; init; } = FallbackRectangle;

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
