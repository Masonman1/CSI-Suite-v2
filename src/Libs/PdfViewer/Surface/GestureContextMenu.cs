using System.Windows.Controls;

namespace PdfViewer;

internal static class GestureContextMenu
{
    internal const string CancelHeader = "Cancel gesture";

    internal const string FinishHeader = "Finish gesture";

    internal static ContextMenu Create(PageSurface page, Action after)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(after);

        var menu = new ContextMenu();
        var cancel = new MenuItem
        {
            Header = CancelHeader,
            IsEnabled = page.Pending
        };
        cancel.Click += (_, _) =>
        {
            page.Cancel();
            after();
        };
        var finish = new MenuItem
        {
            Header = FinishHeader,
            IsEnabled = page.CanFinish
        };
        finish.Click += (_, _) =>
        {
            page.Finish();
            after();
        };
        menu.Items.Add(cancel);
        menu.Items.Add(finish);
        return menu;
    }
}
