using Common.Core;

namespace Common.UI;

public static class WindowPlacementLoad
{
    public static async Task<WindowPlacement> LoadAsync(UIPersistence store, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(report);
        var placement = new WindowPlacement();
        try
        {
            await placement.LoadAsync(store);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            report(ex.Message);
        }

        return placement;
    }
}
