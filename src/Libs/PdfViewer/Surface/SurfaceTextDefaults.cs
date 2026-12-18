using Common.Core;

namespace PdfViewer;

internal static class SurfaceTextDefaults
{
    private const string FontFamilyName = "FontFamily";
    private const string FontSizeName = "FontSize";
    private const string ColorName = "Color";

    internal static string FontFamilyKey => Key(FontFamilyName);

    internal static string FontSizeKey => Key(FontSizeName);

    internal static string ColorKey => Key(ColorName);

    internal static async Task<SurfaceText> LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var familyText = await store.LoadAsync(FontFamilyKey, cancellationToken).ConfigureAwait(false);
        var sizeText = await store.LoadAsync(FontSizeKey, cancellationToken).ConfigureAwait(false);
        var colorText = await store.LoadAsync(ColorKey, cancellationToken).ConfigureAwait(false);
        var familyMissing = string.IsNullOrWhiteSpace(familyText);
        var sizeMissing = string.IsNullOrWhiteSpace(sizeText);
        var colorMissing = string.IsNullOrWhiteSpace(colorText);
        var family = SurfaceText.FallbackFamily;
        if (!familyMissing)
        {
            family = familyText.Trim();
        }

        var size = SurfaceText.FallbackSize;
        if (!sizeMissing && !TryReadSize(sizeText, out size))
        {
            size = SurfaceText.FallbackSize;
        }

        var color = SurfaceText.FallbackColor;
        if (!colorMissing && !SurfaceColor.TryRead(colorText, out color))
        {
            color = SurfaceText.FallbackColor;
        }

        if (familyMissing)
        {
            family = SurfaceText.FallbackFamily;
            await store.SaveAsync(FontFamilyKey, family, cancellationToken).ConfigureAwait(false);
        }

        if (sizeMissing)
        {
            size = SurfaceText.FallbackSize;
            await store.SaveAsync(FontSizeKey, InvariantNumber.Text(size), cancellationToken).ConfigureAwait(false);
        }

        if (colorMissing)
        {
            color = SurfaceText.FallbackColor;
            await store.SaveAsync(ColorKey, color.ToString(), cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceText(family, size, color);
    }

    internal static async Task SaveAsync(
        UIPersistence store,
        SurfaceText text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(FontFamilyKey, text.FontFamily, cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontSizeKey, InvariantNumber.Text(text.FontSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ColorKey, text.Color.ToString(), cancellationToken).ConfigureAwait(false);
    }

    private static string Key(string name)
    {
        return "Surface." + SurfaceToolKind.TextBox + "." + name;
    }

    private static bool TryReadSize(string stored, out double fontSize)
    {
        if (!InvariantNumber.TryRead(stored, out fontSize))
        {
            return false;
        }

        return SurfaceText.IsFontSize(fontSize);
    }
}
