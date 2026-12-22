using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceHighlightDefaults
{
    private const string OpacityName = "Opacity";

    internal static string ColorKey => SurfaceDefaults.ColorKey(SurfaceToolKind.Highlight);

    internal static string OpacityKey => SurfaceValue.Key(SurfaceToolKind.Highlight, OpacityName);

    internal static Color FallbackColor => Colors.Yellow;

    internal const double FallbackOpacity = 0.35;

    internal const double MinimumOpacity = 0;

    internal const double MaximumOpacity = 1;

    internal const double MaximumPercent = 100;

    internal static async Task<(Color Color, double Opacity)> LoadAsync(
        UIPersistence store,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var color = await SurfaceValue.LoadColorAsync(store, ColorKey, FallbackColor, cancellationToken).ConfigureAwait(false);
        var opacity = await SurfaceValue.LoadDoubleAsync(
            store,
            OpacityKey,
            FallbackOpacity,
            IsOpacity,
            cancellationToken).ConfigureAwait(false);
        return (color, opacity);
    }

    internal static async Task SaveAsync(
        UIPersistence store,
        Color color,
        double opacity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(ColorKey, color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(OpacityKey, InvariantNumber.Text(opacity), cancellationToken).ConfigureAwait(false);
    }

    internal static bool IsOpacity(double opacity)
    {
        return double.IsFinite(opacity) && opacity >= MinimumOpacity && opacity <= MaximumOpacity;
    }

    internal static double Percent(double opacity)
    {
        return opacity * MaximumPercent;
    }

    internal static double FromPercent(double percent)
    {
        return percent / MaximumPercent;
    }

    internal static bool IsPercent(double percent)
    {
        return double.IsFinite(percent) && IsOpacity(FromPercent(percent));
    }
}
