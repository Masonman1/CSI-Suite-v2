using System.Windows.Controls;

namespace PdfViewer;

internal static class OutlineTree
{
    public static void Select(TreeView outline, IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(bookmarks);
        if (page < 1 || outline.Items.Count == 0)
        {
            return;
        }

        if (outline.SelectedItem is PdfBookmark selected && selected.Page == page)
        {
            return;
        }

        var bookmark = FindPage(bookmarks, page);
        if (bookmark is null)
        {
            return;
        }

        if (Container(outline, bookmark) is TreeViewItem item)
        {
            item.IsSelected = true;
        }
    }

    public static TreeViewItem? Container(ItemsControl parent, PdfBookmark bookmark)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(bookmark);
        parent.UpdateLayout();
        foreach (var entry in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(entry) is not TreeViewItem node)
            {
                continue;
            }

            if (ReferenceEquals(entry, bookmark))
            {
                return node;
            }

            if (entry is PdfBookmark child && PdfBookmarkEdits.Contains(child, bookmark))
            {
                node.IsExpanded = true;
                node.UpdateLayout();
                var nested = Container(node, bookmark);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static PdfBookmark? FindPage(IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Page == page)
            {
                return bookmark;
            }

            var nested = FindPage(bookmark.Children, page);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
