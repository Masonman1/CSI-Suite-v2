using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal static class StampPicker
{
    internal const string ImportHeader = "Import";

    internal static ContextMenu Open(
        FrameworkElement target,
        IReadOnlyList<StampEntry> entries,
        Action<StampEntry> choose,
        Action import)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(choose);
        ArgumentNullException.ThrowIfNull(import);

        var menu = new ContextMenu
        {
            PlacementTarget = target
        };
        foreach (var entry in entries)
        {
            var item = new MenuItem { Header = entry.Name };
            item.Click += (_, _) => choose(entry);
            menu.Items.Add(item);
        }

        var importItem = new MenuItem { Header = ImportHeader };
        importItem.Click += (_, _) => import();
        menu.Items.Add(importItem);
        target.ContextMenu = menu;
        menu.IsOpen = true;
        return menu;
    }
}
