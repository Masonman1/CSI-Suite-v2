using System.Windows.Controls;

namespace PdfViewer;

internal readonly record struct NavigationMenuCommand(string Header, Func<bool> CanRun, Action Run);

internal static class NavigationContextMenu
{
    internal static ContextMenu Create(params NavigationMenuCommand[] commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (commands.Length == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(commands));
        }

        var menu = new ContextMenu();
        var items = new MenuItem[commands.Length];
        for (var index = 0; index < commands.Length; index++)
        {
            var command = commands[index];
            ArgumentNullException.ThrowIfNull(command.Header);
            ArgumentNullException.ThrowIfNull(command.CanRun);
            ArgumentNullException.ThrowIfNull(command.Run);
            var item = new MenuItem { Header = command.Header };
            item.Click += (_, _) =>
            {
                if (command.CanRun())
                {
                    command.Run();
                }
            };
            items[index] = item;
            menu.Items.Add(item);
        }

        menu.Opened += (_, _) => ApplyEnabled(items, commands);
        ApplyEnabled(items, commands);
        return menu;
    }

    private static void ApplyEnabled(MenuItem[] items, NavigationMenuCommand[] commands)
    {
        for (var index = 0; index < items.Length; index++)
        {
            items[index].IsEnabled = commands[index].CanRun();
        }
    }
}
