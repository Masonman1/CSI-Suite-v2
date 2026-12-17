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

    public TextMarkup(TextMarkupKind kind, int page, Point start, Point end, string text, double fontSize, Color color, TextStyle style)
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

        if (!style.IsValid)
        {
            throw new ArgumentException("Text style is invalid.", nameof(style));
        }

        Kind = kind;
        Page = page;
        Start = start;
        End = end;
        Text = text;
        FontSize = fontSize;
        Color = color;
        Style = style;
    }

    public TextMarkupKind Kind { get; }

    public int Page { get; }

    public Point Start { get; }

    public Point End { get; }

    public string Text { get; }

    public double FontSize { get; }

    public Color Color { get; }

    public TextStyle Style { get; }

    public TextMarkup With(string text, double fontSize, Color color)
    {
        return new TextMarkup(Kind, Page, Start, End, text, fontSize, color, Style);
    }

    public TextMarkup With(double fontSize)
    {
        return new TextMarkup(Kind, Page, Start, End, Text, fontSize, Color, Style);
    }

    public TextMarkup With(TextStyle style)
    {
        return new TextMarkup(Kind, Page, Start, End, Text, FontSize, Color, style);
    }

    public TextMarkup With(Vector delta)
    {
        return new TextMarkup(
            Kind,
            Page,
            new Point(Start.X + delta.X, Start.Y + delta.Y),
            new Point(End.X + delta.X, End.Y + delta.Y),
            Text,
            FontSize,
            Color,
            Style);
    }

    internal static bool IsFontSize(double fontSize)
    {
        return !double.IsNaN(fontSize) && !double.IsInfinity(fontSize) && fontSize > 0;
    }
}
