using Common.Core;

namespace PdfViewer.Surface;

public static class SplitterPositionsSave
{
    public static async Task SaveAsync(
        UIPersistence store,
        SplitterPositions positions,
        double paneWidth,
        double splitRatio,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(report);
        try
        {
            await positions.SaveAsync(store, paneWidth, splitRatio);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            report(ex.Message);
        }
    }
}
