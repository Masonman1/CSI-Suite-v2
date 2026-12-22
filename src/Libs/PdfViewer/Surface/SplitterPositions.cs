using Common.Core;

namespace PdfViewer.Surface;

public sealed class SplitterPositions
{
    private const string PaneWidthKey = "PaneWidth";
    private const string SplitRatioKey = "SplitRatio";
    private const double DefaultRatio = 0.5;

    public double PaneWidth { get; private set; }

    public double SplitRatio { get; private set; } = DefaultRatio;

    public bool HasPaneWidth { get; private set; }

    public async Task LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var paneWidth = await store.LoadAsync(PaneWidthKey, cancellationToken);
        var splitRatio = await store.LoadAsync(SplitRatioKey, cancellationToken);

        if (InvariantNumber.TryRead(paneWidth, out var storedWidth) && storedWidth > 0)
        {
            PaneWidth = storedWidth;
            HasPaneWidth = true;
        }

        if (InvariantNumber.TryRead(splitRatio, out var storedRatio) && IsRatio(storedRatio))
        {
            SplitRatio = storedRatio;
        }
    }

    public async Task SaveAsync(
        UIPersistence store,
        double paneWidth,
        double splitRatio,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (!double.IsFinite(paneWidth) || paneWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(paneWidth));
        }

        if (!IsRatio(splitRatio))
        {
            throw new ArgumentOutOfRangeException(nameof(splitRatio));
        }

        PaneWidth = paneWidth;
        SplitRatio = splitRatio;
        HasPaneWidth = true;
        await store.SaveAsync(PaneWidthKey, InvariantNumber.Text(paneWidth), cancellationToken);
        await store.SaveAsync(SplitRatioKey, InvariantNumber.Text(splitRatio), cancellationToken);
    }

    public static bool IsRatio(double ratio)
    {
        return double.IsFinite(ratio) && ratio > 0 && ratio < 1;
    }
}
