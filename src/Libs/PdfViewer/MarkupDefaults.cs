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
    TextStyle Style = default,
    Color TextColor = default,
    Color FillColor = default,
    double FillOpacity = 0);

internal readonly record struct MarkupToolProfile(
    bool Color,
    bool Stroke,
    bool Opacity,
    bool Arrow,
    bool Text,
    bool Shape,
    bool Fill = false,
    bool TextColor = false)
{
    public bool Any => Color || Stroke || Opacity || Arrow || Text || Shape || Fill || TextColor;
}

internal readonly record struct StoredDefaults(MarkupDefaultValues Values, bool Missing);

internal static class MarkupDefaults
{
    internal const string TextFamily = "Times New Roman";

    public static MarkupToolProfile Profile(MarkupToolKind kind)
    {
        return kind switch
        {
            MarkupToolKind.Line or MarkupToolKind.Rectangle => new(true, true, true, false, false, false),
            MarkupToolKind.Highlight => new(true, false, true, false, false, false),
            MarkupToolKind.Arrow => new(true, true, true, true, false, false),
            MarkupToolKind.Cloud => new(true, true, true, false, false, true),
            MarkupToolKind.Callout => new(true, true, false, true, true, false, true, true),
            MarkupToolKind.Typewriter or MarkupToolKind.TextBox => new(true, false, false, false, true, false),
            _ => default,
        };
    }

    public static TextStyle TextStyleFallback()
    {
        return new TextStyle(TextFamily, false, false, false, TextAlignment.Left);
    }

    public static MarkupDefaultValues Fallback(MarkupToolKind kind)
    {
        var profile = Profile(kind);
        var textOnly = profile.Text && !profile.Stroke && !profile.Opacity && !profile.Arrow && !profile.Shape;
        return new MarkupDefaultValues(
            textOnly ? Colors.Black : Colors.Red,
            MarkupMode.DefaultThickness,
            MarkupMode.DefaultOpacity,
            ArrowEnds.End,
            ArrowHead.Filled,
            ArrowEnd.DefaultSize,
            TextMarkup.DefaultFontSize,
            CloudShape.Rectangular,
            TextStyleFallback(),
            Colors.Black,
            Colors.Transparent,
            0);
    }

    public static async Task<StoredDefaults> ReadAsync(
        UIPersistence store,
        MarkupToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var profile = Profile(kind);
        var values = Fallback(kind);
        if (!profile.Any)
        {
            return new StoredDefaults(values, false);
        }

        var missing = false;
        if (profile.Color)
        {
            var stored = await store.LoadAsync(Key(kind, "Color"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(stored, () => values = values with { Color = ReadColor(stored, values.Color) });
        }

        if (profile.Stroke)
        {
            var stored = await store.LoadAsync(Key(kind, "Thickness"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(stored, () => values = values with { Thickness = ReadNumber(stored, PdfMarkup.IsThickness, values.Thickness) });
        }

        if (profile.Opacity)
        {
            var stored = await store.LoadAsync(Key(kind, "Opacity"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(stored, () => values = values with { Opacity = ReadNumber(stored, PdfMarkup.IsOpacity, values.Opacity) });
        }

        if (profile.Arrow)
        {
            var ends = await store.LoadAsync(Key(kind, "ArrowEnds"), cancellationToken).ConfigureAwait(false);
            var head = await store.LoadAsync(Key(kind, "ArrowHead"), cancellationToken).ConfigureAwait(false);
            var size = await store.LoadAsync(Key(kind, "ArrowSize"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(ends, () => values = values with { Ends = ReadEnum(ends, values.Ends) });
            missing |= Apply(head, () => values = values with { Head = ReadEnum(head, values.Head) });
            missing |= Apply(size, () => values = values with { HeadSize = ReadNumber(size, ArrowEnd.IsSize, values.HeadSize) });
        }

        if (profile.Text)
        {
            var size = await store.LoadAsync(Key(kind, "FontSize"), cancellationToken).ConfigureAwait(false);
            var family = await store.LoadAsync(Key(kind, "FontFamily"), cancellationToken).ConfigureAwait(false);
            var bold = await store.LoadAsync(Key(kind, "Bold"), cancellationToken).ConfigureAwait(false);
            var italic = await store.LoadAsync(Key(kind, "Italic"), cancellationToken).ConfigureAwait(false);
            var underline = await store.LoadAsync(Key(kind, "Underline"), cancellationToken).ConfigureAwait(false);
            var alignment = await store.LoadAsync(Key(kind, "Alignment"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(size, () => values = values with { FontSize = ReadNumber(size, TextMarkup.IsFontSize, values.FontSize) });
            missing |= IsMissing(family) || IsMissing(bold) || IsMissing(italic) || IsMissing(underline) || IsMissing(alignment);
            if (!IsMissing(family) || !IsMissing(bold) || !IsMissing(italic) || !IsMissing(underline) || !IsMissing(alignment))
            {
                values = values with { Style = ReadStyle(family, bold, italic, underline, alignment, values.Style) };
            }
        }

        if (profile.Shape)
        {
            var stored = await store.LoadAsync(Key(kind, "CloudShape"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(stored, () => values = values with { Shape = ReadEnum(stored, values.Shape) });
        }

        if (profile.TextColor)
        {
            var stored = await store.LoadAsync(Key(kind, "TextColor"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(stored, () => values = values with { TextColor = ReadColor(stored, values.TextColor) });
        }

        if (profile.Fill)
        {
            var color = await store.LoadAsync(Key(kind, "FillColor"), cancellationToken).ConfigureAwait(false);
            var opacity = await store.LoadAsync(Key(kind, "FillOpacity"), cancellationToken).ConfigureAwait(false);
            missing |= Apply(color, () => values = values with { FillColor = ReadColor(color, values.FillColor) });
            missing |= Apply(opacity, () => values = values with { FillOpacity = ReadNumber(opacity, PdfMarkup.IsOpacity, values.FillOpacity) });
        }

        return new StoredDefaults(values, missing);
    }

    public static async Task SaveAsync(
        UIPersistence store,
        MarkupToolKind kind,
        MarkupDefaultValues values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        Validate(values);
        var profile = Profile(kind);
        if (profile.Color)
        {
            await store.SaveAsync(Key(kind, "Color"), values.Color.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Stroke)
        {
            await store.SaveAsync(Key(kind, "Thickness"), InvariantNumber.Text(values.Thickness), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Opacity)
        {
            await store.SaveAsync(Key(kind, "Opacity"), InvariantNumber.Text(values.Opacity), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Arrow)
        {
            await store.SaveAsync(Key(kind, "ArrowEnds"), values.Ends.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "ArrowHead"), values.Head.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "ArrowSize"), InvariantNumber.Text(values.HeadSize), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Text)
        {
            await store.SaveAsync(Key(kind, "FontSize"), InvariantNumber.Text(values.FontSize), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "FontFamily"), values.Style.FontFamily, cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "Bold"), values.Style.Bold.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "Italic"), values.Style.Italic.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "Underline"), values.Style.Underline.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "Alignment"), values.Style.Alignment.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Shape)
        {
            await store.SaveAsync(Key(kind, "CloudShape"), values.Shape.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (profile.TextColor)
        {
            await store.SaveAsync(Key(kind, "TextColor"), values.TextColor.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (profile.Fill)
        {
            await store.SaveAsync(Key(kind, "FillColor"), values.FillColor.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(Key(kind, "FillOpacity"), InvariantNumber.Text(values.FillOpacity), cancellationToken).ConfigureAwait(false);
        }
    }

    private static void Validate(MarkupDefaultValues values)
    {
        if (!PdfMarkup.IsThickness(values.Thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(values));
        }

        if (!PdfMarkup.IsOpacity(values.Opacity) || !PdfMarkup.IsOpacity(values.FillOpacity))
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
    }

    private static bool Apply(string stored, Action read)
    {
        if (IsMissing(stored))
        {
            return true;
        }

        read();
        return false;
    }

    private static bool IsMissing(string stored)
    {
        return string.IsNullOrWhiteSpace(stored);
    }

    private static string Key(MarkupToolKind kind, string name)
    {
        return "Markup." + kind.ToString() + "." + name;
    }

    private static Color ReadColor(string stored, Color current)
    {
        if (stored.Length != 9
            || stored[0] != '#'
            || !uint.TryParse(stored.AsSpan(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var argb))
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
        var fallback = current.IsValid ? current : TextStyleFallback();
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
