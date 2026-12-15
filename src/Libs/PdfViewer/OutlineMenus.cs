using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class OutlineMenus
{
    private readonly Func<bool> _allowed;
    private readonly Action<PdfBookmark?> _add;
    private readonly Action<PdfBookmark> _beginRename;
    private readonly Action<PdfBookmark> _delete;

    public OutlineMenus(
        Func<bool> allowed,
        Action<PdfBookmark?> add,
        Action<PdfBookmark> beginRename,
        Action<PdfBookmark> delete)
    {
        _allowed = allowed;
        _add = add;
        _beginRename = beginRename;
        _delete = delete;
    }

    public void PageOpening(ContextMenuEventArgs e)
    {
        if (!_allowed())
        {
            e.Handled = true;
        }
    }

    public void AddRoot()
    {
        Add(null);
    }

    public void OutlineOpening(TreeView outline, MouseButtonEventArgs e, bool cropping)
    {
        if (cropping)
        {
            e.Handled = true;
            return;
        }

        outline.ContextMenu = MenuFor(OutlineHit.BookmarkUnder(e.OriginalSource));
    }

    private void Add(PdfBookmark? parent)
    {
        if (!_allowed())
        {
            return;
        }

        _add(parent);
    }

    private ContextMenu MenuFor(PdfBookmark? bookmark)
    {
        var menu = new ContextMenu();
        if (bookmark is null)
        {
            menu.Items.Add(Item("Add bookmark", (_, _) => Add(null)));
            return menu;
        }

        menu.Items.Add(Item("Rename", (_, _) =>
        {
            if (_allowed())
            {
                _beginRename(bookmark);
            }
        }));
        menu.Items.Add(Item("Add bookmark", (_, _) => Add(bookmark)));
        menu.Items.Add(Item("Delete", (_, _) => _delete(bookmark)));
        return menu;
    }

    private static MenuItem Item(string header, RoutedEventHandler click)
    {
        var item = new MenuItem { Header = header };
        item.Click += click;
        return item;
    }
}
