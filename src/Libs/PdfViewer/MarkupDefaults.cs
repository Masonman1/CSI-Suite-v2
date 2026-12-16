using System.Globalization;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal readonly record struct MarkupDefaultValues(Color Color, double Thickness, double Opacity);

internal static class MarkupDefaults
{
    private const string ColorKey = "Markup.Color";
    private const string ThicknessKey = "Markup.Thickness";
    private const string OpacityKey = "Markup.Opacity";

    public static async Task<MarkupDefaultValues> LoadAsync(
        UIPersistence store,
        MarkupDefaultValues current,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var colorText = await store.LoadAsync(ColorKey, cancellationToken).ConfigureAwait(false);
        var thicknessText = await store.LoadAsync(ThicknessKey, cancellationToken).ConfigureAwait(false);
        var opacityText = await store.LoadAsync(OpacityKey, cancellationToken).ConfigureAwait(false);
        return new MarkupDefaultValues(
            ReadColor(colorText, current.Color),
            ReadNumber(thicknessText, PdfMarkup.IsThickness, current.Thickness),
            ReadNumber(opacityText, PdfMarkup.IsOpacity, current.Opacity));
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

        await store.SaveAsync(ColorKey, values.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ThicknessKey, InvariantNumber.Text(values.Thickness), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(OpacityKey, InvariantNumber.Text(values.Opacity), cancellationToken).ConfigureAwait(false);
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
}
