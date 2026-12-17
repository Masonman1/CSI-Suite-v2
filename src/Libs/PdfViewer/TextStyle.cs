using System.Windows;

namespace PdfViewer;

internal readonly record struct TextStyle
{
    private static readonly Lazy<TextStyle> Fallback = new(CreateDefault);

    public TextStyle(string fontFamily, bool bold, bool italic, bool underline, TextAlignment alignment)
    {
        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            throw new ArgumentException("Font family is required.", nameof(fontFamily));
        }

        if (!IsAlignment(alignment))
        {
            throw new ArgumentOutOfRangeException(nameof(alignment));
        }

        FontFamily = fontFamily;
        Bold = bold;
        Italic = italic;
        Underline = underline;
        Alignment = alignment;
    }

    public string FontFamily { get; init; }

    public bool Bold { get; init; }

    public bool Italic { get; init; }

    public bool Underline { get; init; }

    public TextAlignment Alignment { get; init; }

    public static TextStyle Default => Fallback.Value;

    public bool IsValid => !string.IsNullOrWhiteSpace(FontFamily) && IsAlignment(Alignment);

    internal static bool IsAlignment(TextAlignment alignment)
    {
        return alignment is TextAlignment.Left or TextAlignment.Center or TextAlignment.Right;
    }

    private static TextStyle CreateDefault()
    {
        return new TextStyle(
            OverlayResources.Get<string>(OverlayResources.FontFamilyKey),
            false,
            false,
            false,
            TextAlignment.Left);
    }
}
