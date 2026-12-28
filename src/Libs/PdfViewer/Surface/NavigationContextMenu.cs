using System.Windows.Controls;

namespace PdfViewer;

internal static class NavigationContextMenu
{
    internal static ContextMenu Create(string header, Func<bool> canGo, Action go)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(canGo);
        ArgumentNullException.ThrowIfNull(go);

        var menu = new ContextMenu();
        var item = new MenuItem { Header = header };
        item.Click += (_, _) =>
        {
            if (canGo())
            {
                go();
            }
        };
        menu.Items.Add(item);
        menu.Opened += (_, _) => item.IsEnabled = canGo();
        item.IsEnabled = canGo();
        return menu;
    }
}
