using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceHighlightDefaults
{
    internal static string ColorKey => SurfaceDefaults.ColorKey(SurfaceToolKind.Highlight);

    internal static Color FallbackColor => Colors.Yellow;

    internal static async Task<Color> LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stored = await store.LoadAsync(ColorKey, cancellationToken).ConfigureAwait(false);
        var missing = string.IsNullOrWhiteSpace(stored);
        var color = FallbackColor;
        if (!missing && !SurfaceColor.TryRead(stored, out color))
        {
            color = FallbackColor;
        }

        if (missing)
        {
            color = FallbackColor;
            await store.SaveAsync(ColorKey, color.ToString(), cancellationToken).ConfigureAwait(false);
        }

        return color;
    }

    internal static Task SaveAsync(UIPersistence store, Color color, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.SaveAsync(ColorKey, color.ToString(), cancellationToken);
    }
}
