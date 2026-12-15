using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class OutlineRename
{
    private readonly Action<PdfBookmark, string> _rename;
    private TextBox? _box;
    private PdfBookmark? _target;

    public OutlineRename(Action<PdfBookmark, string> rename)
    {
        _rename = rename;
    }

    public bool IsOpen => _box is not null;

    public void Begin(TreeView outline, PdfBookmark bookmark, bool allowed)
    {
        if (!allowed)
        {
            return;
        }

        Close();
        outline.UpdateLayout();
        var item = Container(outline, bookmark);
        if (item is null)
        {
            return;
        }

        var text = Header(item, bookmark);
        if (text?.Parent is not Grid grid)
        {
            return;
        }

        var box = new TextBox { Text = bookmark.Title };
        box.LostKeyboardFocus += OnLostFocus;
        _box = box;
        _target = bookmark;
        grid.Children.Add(box);
        box.Focus();
        box.SelectAll();
    }

    public void Commit()
    {
        if (_box is null || _target is null)
        {
            return;
        }

        var bookmark = _target;
        var title = _box.Text;
        Close();
        _rename(bookmark, title);
    }

    public void Close()
    {
        if (_box is null)
        {
            return;
        }

        var box = _box;
        _box = null;
        _target = null;
        box.LostKeyboardFocus -= OnLostFocus;
        if (box.Parent is Panel panel)
        {
            panel.Children.Remove(box);
        }
    }

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        Commit();
    }

    internal static TreeViewItem? Container(ItemsControl parent, PdfBookmark bookmark)
    {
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

    private static TextBlock? Header(DependencyObject parent, PdfBookmark bookmark)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is TextBlock text && ReferenceEquals(text.DataContext, bookmark))
            {
                return text;
            }

            var nested = Header(child, bookmark);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
