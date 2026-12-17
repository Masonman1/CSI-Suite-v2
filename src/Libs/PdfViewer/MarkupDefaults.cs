using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal readonly record struct MarkupDefaultValues(
    Color Color,
    double Thickness,
    double Opacity,
    ArrowEnds Ends,
    ArrowHead Head,
    double HeadSize,
    double FontSize,
    CloudShape Shape = CloudShape.Rectangular,
    TextStyle Style = default);

internal static class MarkupDefaults
{
    private const string ColorKey = "Markup.Color";
    private const string ThicknessKey = "Markup.Thickness";
    private const string OpacityKey = "Markup.Opacity";
    private const string EndsKey = "Markup.ArrowEnds";
    private const string HeadKey = "Markup.ArrowHead";
    private const string HeadSizeKey = "Markup.ArrowSize";
    private const string FontSizeKey = "Markup.FontSize";
    private const string ShapeKey = "Markup.CloudShape";
    private const string FontFamilyKey = "Markup.FontFamily";
    private const string BoldKey = "Markup.Bold";
    private const string ItalicKey = "Markup.Italic";
    private const string UnderlineKey = "Markup.Underline";
    private const string AlignmentKey = "Markup.Alignment";

    public static async Task<MarkupDefaultValues> LoadAsync(
        UIPersistence store,
        MarkupDefaultValues current,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var colorText = await store.LoadAsync(ColorKey, cancellationToken).ConfigureAwait(false);
        var thicknessText = await store.LoadAsync(ThicknessKey, cancellationToken).ConfigureAwait(false);
        var opacityText = await store.LoadAsync(OpacityKey, cancellationToken).ConfigureAwait(false);
        var endsText = await store.LoadAsync(EndsKey, cancellationToken).ConfigureAwait(false);
        var headText = await store.LoadAsync(HeadKey, cancellationToken).ConfigureAwait(false);
        var headSizeText = await store.LoadAsync(HeadSizeKey, cancellationToken).ConfigureAwait(false);
        var fontSizeText = await store.LoadAsync(FontSizeKey, cancellationToken).ConfigureAwait(false);
        var shapeText = await store.LoadAsync(ShapeKey, cancellationToken).ConfigureAwait(false);
        var fontFamilyText = await store.LoadAsync(FontFamilyKey, cancellationToken).ConfigureAwait(false);
        var boldText = await store.LoadAsync(BoldKey, cancellationToken).ConfigureAwait(false);
        var italicText = await store.LoadAsync(ItalicKey, cancellationToken).ConfigureAwait(false);
        var underlineText = await store.LoadAsync(UnderlineKey, cancellationToken).ConfigureAwait(false);
        var alignmentText = await store.LoadAsync(AlignmentKey, cancellationToken).ConfigureAwait(false);
        return new MarkupDefaultValues(
            ReadColor(colorText, current.Color),
            ReadNumber(thicknessText, PdfMarkup.IsThickness, current.Thickness),
            ReadNumber(opacityText, PdfMarkup.IsOpacity, current.Opacity),
            ReadEnum(endsText, current.Ends),
            ReadEnum(headText, current.Head),
            ReadNumber(headSizeText, ArrowEnd.IsSize, current.HeadSize),
            ReadNumber(fontSizeText, TextMarkup.IsFontSize, current.FontSize),
            ReadEnum(shapeText, current.Shape),
            ReadStyle(fontFamilyText, boldText, italicText, underlineText, alignmentText, current.Style));
    }

    public static async Task SaveAsync(
        UIPersistence store,
        MarkupDefaultValues values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (!PdfMarkup.IsThickness(values.Thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!PdfMarkup.IsOpacity(values.Opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!ArrowEnd.IsSize(values.HeadSize))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!TextMarkup.IsFontSize(values.FontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!Enum.IsDefined(values.Shape))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!values.Style.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        await store.SaveAsync(ColorKey, values.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ThicknessKey, InvariantNumber.Text(values.Thickness), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(OpacityKey, InvariantNumber.Text(values.Opacity), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(EndsKey, values.Ends.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HeadKey, values.Head.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HeadSizeKey, InvariantNumber.Text(values.HeadSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontSizeKey, InvariantNumber.Text(values.FontSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ShapeKey, values.Shape.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontFamilyKey, values.Style.FontFamily, cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(BoldKey, values.Style.Bold.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ItalicKey, values.Style.Italic.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(UnderlineKey, values.Style.Underline.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(AlignmentKey, values.Style.Alignment.ToString(), cancellationToken).ConfigureAwait(false);
    }

    private static Color ReadColor(string stored, Color current)
    {
        if (stored.Length != 9
            || stored[0] != '#'
            || !uint.TryParse(stored.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb))
        {
            return current;
        }

        return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
    }

    private static double ReadNumber(string stored, Func<double, bool> valid, double current)
    {
        return InvariantNumber.TryRead(stored, out var value) && valid(value) ? value : current;
    }

    private static T ReadEnum<T>(string stored, T current)
        where T : struct, Enum
    {
        return Enum.TryParse(stored, out T value) && Enum.IsDefined(value) ? value : current;
    }

    private static TextStyle ReadStyle(
        string family,
        string bold,
        string italic,
        string underline,
        string alignment,
        TextStyle current)
    {
        var fallback = current.IsValid ? current : TextStyle.Default;
        var fontFamily = string.IsNullOrWhiteSpace(family) ? fallback.FontFamily : family;
        var isBold = bool.TryParse(bold, out var boldValue) ? boldValue : fallback.Bold;
        var isItalic = bool.TryParse(italic, out var italicValue) ? italicValue : fallback.Italic;
        var isUnderline = bool.TryParse(underline, out var underlineValue) ? underlineValue : fallback.Underline;
        var align = Enum.TryParse(alignment, out TextAlignment parsed) && TextStyle.IsAlignment(parsed)
            ? parsed
            : fallback.Alignment;
        return new TextStyle(fontFamily, isBold, isItalic, isUnderline, align);
    }
}
