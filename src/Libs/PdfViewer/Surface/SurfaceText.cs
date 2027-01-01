using System.Windows;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1903:StructuresShouldBeImmutable", Justification = "False positive: readonly struct with init-only members.")]
[SuppressMessage("NDepend", "ND1108:AvoidTransformingAnImmutableTypeIntoAMutableOne", Justification = "False positive: readonly struct did not become mutable.")]
internal readonly struct SurfaceText
{
    public const double FallbackSize = 12;

    public const string FallbackFamily = "Times New Roman";

    public const bool FallbackBold = false;

    public const bool FallbackItalic = false;

    public const bool FallbackUnderline = false;

    public const HorizontalAlignment FallbackHorizontalAlignment = HorizontalAlignment.Left;

    public const VerticalAlignment FallbackVerticalAlignment = VerticalAlignment.Top;

    public const double FallbackFillOpacity = 0;

    public const double FallbackThickness = 1;

    public SurfaceText()
    {
    }

    public SurfaceText(string fontFamily, double fontSize, Color color)
        : this()
    {
        FontFamily = fontFamily;
        FontSize = fontSize;
        Color = color;
        Border = color;
    }

    public static Color FallbackColor => Colors.Black;

    public static Color FallbackFill => Colors.Transparent;

    public string FontFamily
    {
        get;
        init
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Font family is required.", "fontFamily");
            }

            field = value;
        }
    } = FallbackFamily;

    public double FontSize
    {
        get;
        init
        {
            if (!IsFontSize(value))
            {
                throw new ArgumentOutOfRangeException("fontSize");
            }

            field = value;
        }
    } = FallbackSize;

    public Color Color { get; init; } = FallbackColor;

    public bool Bold { get; init; } = FallbackBold;

    public bool Italic { get; init; } = FallbackItalic;

    public bool Underline { get; init; } = FallbackUnderline;

    public HorizontalAlignment HorizontalAlignment
    {
        get;
        init
        {
            if (!IsHorizontalAlignment(value))
            {
                throw new ArgumentOutOfRangeException("horizontalAlignment");
            }

            field = value;
        }
    } = FallbackHorizontalAlignment;

    public VerticalAlignment VerticalAlignment
    {
        get;
        init
        {
            if (!IsVerticalAlignment(value))
            {
                throw new ArgumentOutOfRangeException("verticalAlignment");
            }

            field = value;
        }
    } = FallbackVerticalAlignment;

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

    public double Thickness
    {
        get;
        init
        {
            if (!SurfaceStroke.IsThickness(value))
            {
                throw new ArgumentOutOfRangeException("thickness");
            }

            field = value;
        }
    } = FallbackThickness;

    public Color Border { get; init; }

    public static bool IsFontSize(double fontSize)
    {
        return double.IsFinite(fontSize) && fontSize > 0;
    }

    public static bool IsHorizontalAlignment(HorizontalAlignment alignment)
    {
        return alignment is HorizontalAlignment.Left or HorizontalAlignment.Center or HorizontalAlignment.Right;
    }

    public static bool IsVerticalAlignment(VerticalAlignment alignment)
    {
        return alignment is VerticalAlignment.Top or VerticalAlignment.Center or VerticalAlignment.Bottom;
    }
}
