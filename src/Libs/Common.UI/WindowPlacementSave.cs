using Common.Core;

namespace Common.UI;

public static class WindowPlacementSave
{
    public static async Task SaveAsync(
        UIPersistence store,
        WindowPlacement placement,
        (double Left, double Top, double Width, double Height, string State) bounds,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(report);
        try
        {
            await placement.LoadAsync(store);
            var finite = WindowBounds.Finite(bounds.Left, bounds.Top, bounds.Width, bounds.Height, placement);
            await placement.SaveAsync(store, finite.Left, finite.Top, finite.Width, finite.Height, bounds.State);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            report(ex.Message);
        }
    }
}
