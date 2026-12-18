using System.Globalization;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceDefaults
{
    private const string ColorName = "Color";
    private const string ThicknessName = "Thickness";

    public static async Task<SurfaceStroke> LoadAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var colorKey = ColorKey(kind);
        var thicknessKey = ThicknessKey(kind);
        var colorText = await store.LoadAsync(colorKey, cancellationToken).ConfigureAwait(false);
        var thicknessText = await store.LoadAsync(thicknessKey, cancellationToken).ConfigureAwait(false);
        var colorMissing = string.IsNullOrWhiteSpace(colorText);
        var thicknessMissing = string.IsNullOrWhiteSpace(thicknessText);
        var color = SurfaceStroke.FallbackColor;
        if (!colorMissing && !TryReadColor(colorText, out color))
        {
            color = SurfaceStroke.FallbackColor;
        }

        var thickness = SurfaceStroke.FallbackThickness;
        if (!thicknessMissing && !TryReadThickness(thicknessText, out thickness))
        {
            thickness = SurfaceStroke.FallbackThickness;
        }

        if (colorMissing)
        {
            color = SurfaceStroke.FallbackColor;
            await store.SaveAsync(colorKey, color.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (thicknessMissing)
        {
            thickness = SurfaceStroke.FallbackThickness;
            await store.SaveAsync(thicknessKey, InvariantNumber.Text(thickness), cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceStroke(color, thickness);
    }

    public static async Task SaveAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        SurfaceStroke stroke,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        await store.SaveAsync(ColorKey(kind), stroke.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ThicknessKey(kind), InvariantNumber.Text(stroke.Thickness), cancellationToken).ConfigureAwait(false);
    }

    internal static string ColorKey(SurfaceToolKind kind)
    {
        return Key(kind, ColorName);
    }

    internal static string ThicknessKey(SurfaceToolKind kind)
    {
        return Key(kind, ThicknessName);
    }

    private static string Key(SurfaceToolKind kind, string name)
    {
        return "Surface." + kind.ToString() + "." + name;
    }

    private static bool TryReadColor(string stored, out Color color)
    {
        color = default;
        if (stored.Length != 9)
        {
            return false;
        }

        if (stored[0] != '#')
        {
            return false;
        }

        if (!uint.TryParse(stored.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
        {
            return false;
        }

        color = Color.FromArgb((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
        return true;
    }

    private static bool TryReadThickness(string stored, out double thickness)
    {
        if (!InvariantNumber.TryRead(stored, out thickness))
        {
            return false;
        }

        return SurfaceStroke.IsThickness(thickness);
    }
}
