using System.Globalization;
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
    CloudShape Shape = CloudShape.Rectangular);

internal static class MarkupDefaults
{
    private const string ColorKey = "Markup.Color";
    private const string ThicknessKey = "Markup.Thickness";
    private const string OpacityKey = "Markup.Opacity";
    private const string EndsKey = "Markup.ArrowEnds";
    private const string HeadKey = "Markup.ArrowHead";
    private const string HeadSizeKey = "Markup.ArrowSize";
    private const string FontSizeKey = "Markup.FontSize";
    private const string ShapeKey = "Markup.CloudShape";

    public static async Task<MarkupDefaultValues> LoadAsync(
        UIPersistence store,
        MarkupDefaultValues current,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var colorText = await store.LoadAsync(ColorKey, cancellationToken).ConfigureAwait(false);
        var thicknessText = await store.LoadAsync(ThicknessKey, cancellationToken).ConfigureAwait(false);
        var opacityText = await store.LoadAsync(OpacityKey, cancellationToken).ConfigureAwait(false);
        var endsText = await store.LoadAsync(EndsKey, cancellationToken).ConfigureAwait(false);
        var headText = await store.LoadAsync(HeadKey, cancellationToken).ConfigureAwait(false);
        var headSizeText = await store.LoadAsync(HeadSizeKey, cancellationToken).ConfigureAwait(false);
        var fontSizeText = await store.LoadAsync(FontSizeKey, cancellationToken).ConfigureAwait(false);
        var shapeText = await store.LoadAsync(ShapeKey, cancellationToken).ConfigureAwait(false);
        return new MarkupDefaultValues(
            ReadColor(colorText, current.Color),
            ReadNumber(thicknessText, PdfMarkup.IsThickness, current.Thickness),
            ReadNumber(opacityText, PdfMarkup.IsOpacity, current.Opacity),
            ReadEnum(endsText, current.Ends),
            ReadEnum(headText, current.Head),
            ReadNumber(headSizeText, ArrowEnd.IsSize, current.HeadSize),
            ReadNumber(fontSizeText, TextMarkup.IsFontSize, current.FontSize),
            ReadEnum(shapeText, current.Shape));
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

        await store.SaveAsync(ColorKey, values.Color.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ThicknessKey, InvariantNumber.Text(values.Thickness), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(OpacityKey, InvariantNumber.Text(values.Opacity), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(EndsKey, values.Ends.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HeadKey, values.Head.ToString(), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(HeadSizeKey, InvariantNumber.Text(values.HeadSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(FontSizeKey, InvariantNumber.Text(values.FontSize), cancellationToken).ConfigureAwait(false);
        await store.SaveAsync(ShapeKey, values.Shape.ToString(), cancellationToken).ConfigureAwait(false);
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

    private static T ReadEnum<T>(string stored, T current)
        where T : struct, Enum
    {
        return Enum.TryParse(stored, out T value) && Enum.IsDefined(value) ? value : current;
    }
}
