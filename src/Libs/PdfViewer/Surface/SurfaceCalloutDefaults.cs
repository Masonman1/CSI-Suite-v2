using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceCalloutDefaults
{
    private const string BorderName = "BorderColor";
    private const string TextName = "TextColor";
    private const string FillName = "FillColor";
    private const string OpacityName = "FillOpacity";

    internal static string FillColorKey => Key(FillName);

    internal static string FillOpacityKey => Key(OpacityName);

    internal static async Task<SurfaceCallout> LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var borderText = await store.LoadAsync(Key(BorderName), cancellationToken).ConfigureAwait(false);
        var textText = await store.LoadAsync(Key(TextName), cancellationToken).ConfigureAwait(false);
        var fillText = await store.LoadAsync(Key(FillName), cancellationToken).ConfigureAwait(false);
        var opacityText = await store.LoadAsync(Key(OpacityName), cancellationToken).ConfigureAwait(false);
        var border = ReadColor(borderText, SurfaceCallout.FallbackBorder);
        var text = ReadColor(textText, SurfaceCallout.FallbackText);
        var fill = ReadColor(fillText, SurfaceCallout.FallbackFill);
        var opacity = SurfaceCallout.FallbackFillOpacity;
        var opacityMissing = string.IsNullOrWhiteSpace(opacityText);
        if (!opacityMissing && !TryReadOpacity(opacityText, out opacity))
        {
            opacity = SurfaceCallout.FallbackFillOpacity;
        }

        if (string.IsNullOrWhiteSpace(borderText))
        {
            border = SurfaceCallout.FallbackBorder;
            await store.SaveAsync(Key(BorderName), border.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(textText))
        {
            text = SurfaceCallout.FallbackText;
            await store.SaveAsync(Key(TextName), text.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(fillText))
        {
            fill = SurfaceCallout.FallbackFill;
            await store.SaveAsync(Key(FillName), fill.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (opacityMissing)
        {
            opacity = SurfaceCallout.FallbackFillOpacity;
            await store.SaveAsync(Key(OpacityName), InvariantNumber.Text(opacity), cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceCallout(border, text, fill, opacity);
    }

    internal static async Task SaveAsync(
        UIPersistence store,
        SurfaceCallout callout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(Key(BorderName), callout.Border.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(Key(TextName), callout.Text.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(Key(FillName), callout.Fill.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(Key(OpacityName), InvariantNumber.Text(callout.FillOpacity), cancellationToken).ConfigureAwait(false);
    }

    private static string Key(string name)
    {
        return "Surface." + SurfaceToolKind.Callout + "." + name;
    }

    private static Color ReadColor(string stored, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(stored) || !SurfaceColor.TryRead(stored, out var color))
        {
            return fallback;
        }

        return color;
    }

    private static bool TryReadOpacity(string stored, out double fillOpacity)
    {
        if (!InvariantNumber.TryRead(stored, out fillOpacity))
        {
            return false;
        }

        return SurfaceCallout.IsOpacity(fillOpacity);
    }
}
