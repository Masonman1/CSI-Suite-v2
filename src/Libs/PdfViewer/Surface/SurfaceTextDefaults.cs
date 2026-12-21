using System.Windows;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceTextDefaults
{
    private const string FontFamilyName = "FontFamily";
    private const string FontSizeName = "FontSize";
    private const string ColorName = "Color";
    private const string BoldName = "Bold";
    private const string ItalicName = "Italic";
    private const string UnderlineName = "Underline";
    private const string HorizontalAlignmentName = "HorizontalAlignment";
    private const string VerticalAlignmentName = "VerticalAlignment";
    private const string FillColorName = "FillColor";
    private const string FillOpacityName = "FillOpacity";

    internal static string FontFamilyKey => Key(FontFamilyName);

    internal static string FontSizeKey => Key(FontSizeName);

    internal static string ColorKey => Key(ColorName);

    internal static string BoldKey => Key(BoldName);

    internal static string ItalicKey => Key(ItalicName);

    internal static string UnderlineKey => Key(UnderlineName);

    internal static string HorizontalAlignmentKey => Key(HorizontalAlignmentName);

    internal static string VerticalAlignmentKey => Key(VerticalAlignmentName);

    internal static string FillColorKey => Key(FillColorName);

    internal static string FillOpacityKey => Key(FillOpacityName);

    internal static async Task<SurfaceText> LoadAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var family = await SurfaceValue.LoadStringAsync(
            store,
            FontFamilyKey,
            SurfaceText.FallbackFamily,
            cancellationToken).ConfigureAwait(false);
        var size = await SurfaceValue.LoadDoubleAsync(
            store,
            FontSizeKey,
            SurfaceText.FallbackSize,
            SurfaceText.IsFontSize,
            cancellationToken).ConfigureAwait(false);
        var color = await SurfaceValue.LoadColorAsync(
            store,
            ColorKey,
            SurfaceText.FallbackColor,
            cancellationToken).ConfigureAwait(false);
        var bold = await SurfaceValue.LoadBoolAsync(
            store,
            BoldKey,
            SurfaceText.FallbackBold,
            cancellationToken).ConfigureAwait(false);
        var italic = await SurfaceValue.LoadBoolAsync(
            store,
            ItalicKey,
            SurfaceText.FallbackItalic,
            cancellationToken).ConfigureAwait(false);
        var underline = await SurfaceValue.LoadBoolAsync(
            store,
            UnderlineKey,
            SurfaceText.FallbackUnderline,
            cancellationToken).ConfigureAwait(false);
        var horizontal = ReadHorizontal(
            await SurfaceValue.LoadStringAsync(
                store,
                HorizontalAlignmentKey,
                SurfaceText.FallbackHorizontalAlignment.ToString(),
                cancellationToken).ConfigureAwait(false));
        var vertical = ReadVertical(
            await SurfaceValue.LoadStringAsync(
                store,
                VerticalAlignmentKey,
                SurfaceText.FallbackVerticalAlignment.ToString(),
                cancellationToken).ConfigureAwait(false));
        var fill = SurfaceText.FallbackFill;
        var fillOpacity = SurfaceText.FallbackFillOpacity;
        if (kind == SurfaceToolKind.TextBox)
        {
            fill = await SurfaceValue.LoadColorAsync(
                store,
                FillColorKey,
                SurfaceText.FallbackFill,
                cancellationToken).ConfigureAwait(false);
            fillOpacity = await SurfaceValue.LoadDoubleAsync(
                store,
                FillOpacityKey,
                SurfaceText.FallbackFillOpacity,
                SurfaceCallout.IsOpacity,
                cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceText(
            family,
            size,
            color,
            bold,
            italic,
            underline,
            horizontal,
            vertical,
            fill,
            fillOpacity);
    }

    internal static async Task SaveAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        SurfaceText text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(FontFamilyKey, text.FontFamily, cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontSizeKey, InvariantNumber.Text(text.FontSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ColorKey, text.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(BoldKey, text.Bold.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ItalicKey, text.Italic.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(UnderlineKey, text.Underline.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HorizontalAlignmentKey, text.HorizontalAlignment.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(VerticalAlignmentKey, text.VerticalAlignment.ToString(), cancellationToken).ConfigureAwait(false);
        if (kind == SurfaceToolKind.TextBox)
        {
            await store.SaveAsync(FillColorKey, text.Fill.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(FillOpacityKey, InvariantNumber.Text(text.FillOpacity), cancellationToken).ConfigureAwait(false);
        }
    }

    private static string Key(string name)
    {
        return SurfaceValue.Key(SurfaceToolKind.TextBox, name);
    }

    private static HorizontalAlignment ReadHorizontal(string stored)
    {
        if (Enum.TryParse(stored, ignoreCase: true, out HorizontalAlignment alignment)
            && SurfaceText.IsHorizontalAlignment(alignment))
        {
            return alignment;
        }

        return SurfaceText.FallbackHorizontalAlignment;
    }

    private static VerticalAlignment ReadVertical(string stored)
    {
        if (Enum.TryParse(stored, ignoreCase: true, out VerticalAlignment alignment)
            && SurfaceText.IsVerticalAlignment(alignment))
        {
            return alignment;
        }

        return SurfaceText.FallbackVerticalAlignment;
    }
}
