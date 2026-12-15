using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal enum TextMarkupKind
{
    Typewriter,
    TextBox
}

internal sealed class TextMarkup
{
    public const double DefaultFontSize = 12;

    public TextMarkup(TextMarkupKind kind, int page, Point start, Point end, string text, double fontSize, Color color)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        ArgumentNullException.ThrowIfNull(text);
        if (!IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        Kind = kind;
        Page = page;
        Start = start;
        End = end;
        Text = text;
        FontSize = fontSize;
        Color = color;
    }

    public TextMarkupKind Kind { get; }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public string Text { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public TextMarkup With(string text, double fontSize, Color color)
    {
        return new TextMarkup(Kind, Page, Start, End, text, fontSize, color);
    }

    internal static bool IsFontSize(double fontSize)
    {
        return !double.IsNaN(fontSize) && !double.IsInfinity(fontSize) && fontSize > 0;
    }
}
