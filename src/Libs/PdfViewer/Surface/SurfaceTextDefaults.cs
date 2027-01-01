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
    private const string ThicknessName = "Thickness";
    private const string BorderColorName = "BorderColor";

    internal static string FontFamilyKey(SurfaceToolKind kind) => Key(kind, FontFamilyName);

    internal static string FontSizeKey(SurfaceToolKind kind) => Key(kind, FontSizeName);

    internal static string ColorKey(SurfaceToolKind kind) => Key(kind, ColorName);

    internal static string BoldKey(SurfaceToolKind kind) => Key(kind, BoldName);

    internal static string ItalicKey(SurfaceToolKind kind) => Key(kind, ItalicName);

    internal static string UnderlineKey(SurfaceToolKind kind) => Key(kind, UnderlineName);

    internal static string HorizontalAlignmentKey(SurfaceToolKind kind) => Key(kind, HorizontalAlignmentName);

    internal static string VerticalAlignmentKey(SurfaceToolKind kind) => Key(kind, VerticalAlignmentName);

    internal static string FillColorKey => Key(SurfaceToolKind.TextBox, FillColorName);

    internal static string FillOpacityKey => Key(SurfaceToolKind.TextBox, FillOpacityName);

    internal static string ThicknessKey => Key(SurfaceToolKind.TextBox, ThicknessName);

    internal static string BorderColorKey => Key(SurfaceToolKind.TextBox, BorderColorName);

    internal static async Task<SurfaceText> LoadAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var family = await SurfaceValue.LoadStringAsync(
            store,
            FontFamilyKey(kind),
            SurfaceText.FallbackFamily,
            cancellationToken).ConfigureAwait(false);
        var size = await SurfaceValue.LoadDoubleAsync(
            store,
            FontSizeKey(kind),
            SurfaceText.FallbackSize,
            SurfaceText.IsFontSize,
            cancellationToken).ConfigureAwait(false);
        var color = await SurfaceValue.LoadColorAsync(
            store,
            ColorKey(kind),
            SurfaceText.FallbackColor,
            cancellationToken).ConfigureAwait(false);
        var bold = await SurfaceValue.LoadBoolAsync(
            store,
            BoldKey(kind),
            SurfaceText.FallbackBold,
            cancellationToken).ConfigureAwait(false);
        var italic = await SurfaceValue.LoadBoolAsync(
            store,
            ItalicKey(kind),
            SurfaceText.FallbackItalic,
            cancellationToken).ConfigureAwait(false);
        var underline = await SurfaceValue.LoadBoolAsync(
            store,
            UnderlineKey(kind),
            SurfaceText.FallbackUnderline,
            cancellationToken).ConfigureAwait(false);
        var horizontal = SurfaceAlignment.ReadHorizontal(
            await SurfaceValue.LoadStringAsync(
                store,
                HorizontalAlignmentKey(kind),
                SurfaceText.FallbackHorizontalAlignment.ToString(),
                cancellationToken).ConfigureAwait(false));
        var vertical = SurfaceAlignment.ReadVertical(
            await SurfaceValue.LoadStringAsync(
                store,
                VerticalAlignmentKey(kind),
                SurfaceText.FallbackVerticalAlignment.ToString(),
                cancellationToken).ConfigureAwait(false));
        var fill = SurfaceText.FallbackFill;
        var fillOpacity = SurfaceText.FallbackFillOpacity;
        var thickness = SurfaceText.FallbackThickness;
        var border = color;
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
            thickness = await SurfaceValue.LoadDoubleAsync(
                store,
                ThicknessKey,
                SurfaceText.FallbackThickness,
                SurfaceStroke.IsThickness,
                cancellationToken).ConfigureAwait(false);
            border = await SurfaceValue.LoadColorAsync(
                store,
                BorderColorKey,
                color,
                cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceText
        {
            FontFamily = family,
            FontSize = size,
            Color = color,
            Bold = bold,
            Italic = italic,
            Underline = underline,
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            Fill = fill,
            FillOpacity = fillOpacity,
            Thickness = thickness,
            Border = border
        };
    }

    internal static async Task SaveAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        SurfaceText text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(FontFamilyKey(kind), text.FontFamily, cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontSizeKey(kind), InvariantNumber.Text(text.FontSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ColorKey(kind), text.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(BoldKey(kind), text.Bold.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ItalicKey(kind), text.Italic.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(UnderlineKey(kind), text.Underline.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HorizontalAlignmentKey(kind), text.HorizontalAlignment.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(VerticalAlignmentKey(kind), text.VerticalAlignment.ToString(), cancellationToken).ConfigureAwait(false);
        if (kind == SurfaceToolKind.TextBox)
        {
            await store.SaveAsync(FillColorKey, text.Fill.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(FillOpacityKey, InvariantNumber.Text(text.FillOpacity), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(ThicknessKey, InvariantNumber.Text(text.Thickness), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(BorderColorKey, text.Border.ToString(), cancellationToken).ConfigureAwait(false);
        }
    }

    private static string Key(SurfaceToolKind kind, string name)
    {
        return SurfaceValue.Key(kind, name);
    }
}
