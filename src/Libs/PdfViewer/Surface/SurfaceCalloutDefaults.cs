using Common.Core;

namespace PdfViewer;

internal static class SurfaceCalloutDefaults
{
    private const string BorderName = "BorderColor";
    private const string TextName = "TextColor";
    private const string FillName = "FillColor";
    private const string OpacityName = "FillOpacity";
    private const string ThicknessName = "Thickness";

    internal static string FillColorKey => Key(FillName);

    internal static string FillOpacityKey => Key(OpacityName);

    internal static string ThicknessKey => Key(ThicknessName);

    internal static async Task<SurfaceCallout> LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var border = await SurfaceValue.LoadColorAsync(
            store,
            Key(BorderName),
            SurfaceCallout.FallbackBorder,
            cancellationToken).ConfigureAwait(false);
        var text = await SurfaceValue.LoadColorAsync(
            store,
            Key(TextName),
            SurfaceCallout.FallbackText,
            cancellationToken).ConfigureAwait(false);
        var fill = await SurfaceValue.LoadColorAsync(
            store,
            Key(FillName),
            SurfaceCallout.FallbackFill,
            cancellationToken).ConfigureAwait(false);
        var opacity = await SurfaceValue.LoadDoubleAsync(
            store,
            Key(OpacityName),
            SurfaceCallout.FallbackFillOpacity,
            SurfaceCallout.IsOpacity,
            cancellationToken).ConfigureAwait(false);
        var thickness = await SurfaceValue.LoadDoubleAsync(
            store,
            Key(ThicknessName),
            SurfaceCallout.FallbackThickness,
            SurfaceStroke.IsThickness,
            cancellationToken).ConfigureAwait(false);
        return new SurfaceCallout(border, text, fill, opacity, thickness);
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
        await store.SaveAsync(Key(ThicknessName), InvariantNumber.Text(callout.Thickness), cancellationToken).ConfigureAwait(false);
    }

    private static string Key(string name)
    {
        return SurfaceValue.Key(SurfaceToolKind.Callout, name);
    }
}
