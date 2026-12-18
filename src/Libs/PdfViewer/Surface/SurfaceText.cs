using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceText
{
    public const double FallbackSize = 12;

    public const string FallbackFamily = "Times New Roman";

    public SurfaceText(string fontFamily, double fontSize, Color color)
    {
        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            throw new ArgumentException("Font family is required.", nameof(fontFamily));
        }

        if (!IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        FontFamily = fontFamily;
        FontSize = fontSize;
        Color = color;
    }

    public static Color FallbackColor => Colors.Black;

    public string FontFamily { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public static bool IsFontSize(double fontSize)
    {
        return double.IsFinite(fontSize) && fontSize > 0;
    }
}
