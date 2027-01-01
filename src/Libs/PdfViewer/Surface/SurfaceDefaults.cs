using Common.Core;

namespace PdfViewer;

internal static class SurfaceDefaults
{
    private const string ColorName = "Color";
    private const string ThicknessName = "Thickness";
    private const string FillColorName = "FillColor";
    private const string FillOpacityName = "FillOpacity";
    private const string ScallopName = "ScallopSize";
    private const string ArrowSizeName = "ArrowSize";
    private const string InvertName = "Invert";
    private const string RectangleName = "Rectangle";

    public static async Task<SurfaceStroke> LoadAsync(
        UIPersistence store,
        SurfaceToolKind kind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var color = await SurfaceValue.LoadColorAsync(
            store,
            ColorKey(kind),
            SurfaceStroke.FallbackColor,
            cancellationToken).ConfigureAwait(false);
        var thickness = await SurfaceValue.LoadDoubleAsync(
            store,
            ThicknessKey(kind),
            SurfaceStroke.FallbackThickness,
            SurfaceStroke.IsThickness,
            cancellationToken).ConfigureAwait(false);
        var fill = SurfaceStroke.FallbackFill;
        var fillOpacity = SurfaceStroke.FallbackFillOpacity;
        var scallop = SurfaceStroke.FallbackScallop;
        var arrowSize = SurfaceStroke.FallbackArrowSize;
        var invert = SurfaceStroke.FallbackInvert;
        var rectangle = SurfaceStroke.FallbackRectangle;
        if (HasFill(kind))
        {
            fill = await SurfaceValue.LoadColorAsync(
                store,
                FillColorKey(kind),
                SurfaceStroke.FallbackFill,
                cancellationToken).ConfigureAwait(false);
            fillOpacity = await SurfaceValue.LoadDoubleAsync(
                store,
                FillOpacityKey(kind),
                SurfaceStroke.FallbackFillOpacity,
                SurfaceCallout.IsOpacity,
                cancellationToken).ConfigureAwait(false);
        }

        if (kind == SurfaceToolKind.Cloud)
        {
            scallop = await SurfaceValue.LoadDoubleAsync(
                store,
                ScallopKey(kind),
                SurfaceStroke.FallbackScallop,
                SurfaceStroke.IsScallop,
                cancellationToken).ConfigureAwait(false);
            invert = await SurfaceValue.LoadBoolAsync(
                store,
                InvertKey(kind),
                SurfaceStroke.FallbackInvert,
                cancellationToken).ConfigureAwait(false);
            rectangle = await SurfaceValue.LoadBoolAsync(
                store,
                RectangleKey(kind),
                SurfaceStroke.FallbackRectangle,
                cancellationToken).ConfigureAwait(false);
        }

        if (kind == SurfaceToolKind.Arrow)
        {
            arrowSize = await SurfaceValue.LoadDoubleAsync(
                store,
                ArrowSizeKey(kind),
                SurfaceStroke.FallbackArrowSize,
                SurfaceStroke.IsArrowSize,
                cancellationToken).ConfigureAwait(false);
        }

        return new SurfaceStroke
        {
            Color = color,
            Thickness = thickness,
            Fill = fill,
            FillOpacity = fillOpacity,
            Scallop = scallop,
            ArrowSize = arrowSize,
            Invert = invert,
            Rectangle = rectangle
        };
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
        if (HasFill(kind))
        {
            await store.SaveAsync(FillColorKey(kind), stroke.Fill.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(FillOpacityKey(kind), InvariantNumber.Text(stroke.FillOpacity), cancellationToken).ConfigureAwait(false);
        }

        if (kind == SurfaceToolKind.Cloud)
        {
            await store.SaveAsync(ScallopKey(kind), InvariantNumber.Text(stroke.Scallop), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(InvertKey(kind), stroke.Invert.ToString(), cancellationToken).ConfigureAwait(false);
            await store.SaveAsync(RectangleKey(kind), stroke.Rectangle.ToString(), cancellationToken).ConfigureAwait(false);
        }

        if (kind == SurfaceToolKind.Arrow)
        {
            await store.SaveAsync(ArrowSizeKey(kind), InvariantNumber.Text(stroke.ArrowSize), cancellationToken).ConfigureAwait(false);
        }
    }

    internal static string ColorKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, ColorName);
    }

    internal static string ThicknessKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, ThicknessName);
    }

    internal static string FillColorKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, FillColorName);
    }

    internal static string FillOpacityKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, FillOpacityName);
    }

    internal static string ScallopKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, ScallopName);
    }

    internal static string ArrowSizeKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, ArrowSizeName);
    }

    internal static string InvertKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, InvertName);
    }

    internal static string RectangleKey(SurfaceToolKind kind)
    {
        return SurfaceValue.Key(kind, RectangleName);
    }

    private static bool HasFill(SurfaceToolKind kind)
    {
        return kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Cloud;
    }
}
