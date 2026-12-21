using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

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

    public SurfaceText(string fontFamily, double fontSize, Color color)
        : this(
            fontFamily,
            fontSize,
            color,
            FallbackBold,
            FallbackItalic,
            FallbackUnderline,
            FallbackHorizontalAlignment,
            FallbackVerticalAlignment,
            FallbackFill,
            FallbackFillOpacity,
            FallbackThickness,
            color)
    {
    }

    public SurfaceText(
        string fontFamily,
        double fontSize,
        Color color,
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment)
        : this(
            fontFamily,
            fontSize,
            color,
            bold,
            italic,
            underline,
            horizontalAlignment,
            verticalAlignment,
            FallbackFill,
            FallbackFillOpacity,
            FallbackThickness,
            color)
    {
    }

    public SurfaceText(
        string fontFamily,
        double fontSize,
        Color color,
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment,
        Color fill,
        double fillOpacity,
        Color border)
        : this(
            fontFamily,
            fontSize,
            color,
            bold,
            italic,
            underline,
            horizontalAlignment,
            verticalAlignment,
            fill,
            fillOpacity,
            FallbackThickness,
            border)
    {
    }

    public SurfaceText(
        string fontFamily,
        double fontSize,
        Color color,
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment,
        Color fill,
        double fillOpacity,
        double thickness,
        Color border)
    {
        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            throw new ArgumentException("Font family is required.", nameof(fontFamily));
        }

        if (!IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        if (!IsHorizontalAlignment(horizontalAlignment))
        {
            throw new ArgumentOutOfRangeException(nameof(horizontalAlignment));
        }

        if (!IsVerticalAlignment(verticalAlignment))
        {
            throw new ArgumentOutOfRangeException(nameof(verticalAlignment));
        }

        if (!SurfaceCallout.IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
        }

        if (!SurfaceStroke.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        FontFamily = fontFamily;
        FontSize = fontSize;
        Color = color;
        Bold = bold;
        Italic = italic;
        Underline = underline;
        HorizontalAlignment = horizontalAlignment;
        VerticalAlignment = verticalAlignment;
        Fill = fill;
        FillOpacity = fillOpacity;
        Thickness = thickness;
        Border = border;
    }

    public static Color FallbackColor => Colors.Black;

    public static Color FallbackFill => Colors.Transparent;

    public string FontFamily { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public bool Bold { get; }

    public bool Italic { get; }

    public bool Underline { get; }

    public HorizontalAlignment HorizontalAlignment { get; }

    public VerticalAlignment VerticalAlignment { get; }

    public Color Fill { get; }

    public double FillOpacity { get; }

    public double Thickness { get; }

    public Color Border { get; }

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
