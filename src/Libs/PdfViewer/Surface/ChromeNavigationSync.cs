using System.Globalization;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class ChromeNavigationSync
{
    private const int FirstPage = 1;
    private const string VectorLabel = "Vector";
    private const string BitmapLabel = "Bitmap";

    private readonly TextBox _pageField;
    private readonly TextBlock _pageLabel;
    private readonly Func<ListBox> _pageList;
    private readonly Func<TreeView> _bookmarkTree;
    private readonly MenuItem _save;
    private readonly Button _renderMode;
    private readonly DocumentPaneLayout _layout;
    private int _pageNumber;

    public ChromeNavigationSync(
        TextBox pageField,
        TextBlock pageLabel,
        Func<ListBox> pageList,
        Func<TreeView> bookmarkTree,
        MenuItem save,
        Button renderMode,
        DocumentPaneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(pageField);
        ArgumentNullException.ThrowIfNull(pageLabel);
        ArgumentNullException.ThrowIfNull(pageList);
        ArgumentNullException.ThrowIfNull(bookmarkTree);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(renderMode);
        ArgumentNullException.ThrowIfNull(layout);
        _pageField = pageField;
        _pageLabel = pageLabel;
        _pageList = pageList;
        _bookmarkTree = bookmarkTree;
        _save = save;
        _renderMode = renderMode;
        _layout = layout;
    }

    internal int PageNumber => _pageNumber;

    internal int VisualPage
    {
        get
        {
            if (_layout.FocusSession is not DocumentSession session || _pageNumber < FirstPage)
            {
                return 0;
            }

            var selected = session.IndexOf(_pageNumber);
            return selected < 0 ? 0 : selected + FirstPage;
        }
    }

    internal bool Refreshing { get; private set; }

    internal void BeginRefresh()
    {
        Refreshing = true;
    }

    internal void EndRefresh()
    {
        Refreshing = false;
    }

    internal void SyncChrome()
    {
        SyncRenderMode();
        var page = _layout.FocusNumber;
        if (_layout.FocusSession is not DocumentSession session || page < FirstPage)
        {
            return;
        }

        _pageNumber = page;
        BeginRefresh();
        var selected = session.IndexOf(page);
        _pageField.Text = (selected + FirstPage).ToString(CultureInfo.InvariantCulture);
        _pageLabel.Text = string.Create(CultureInfo.InvariantCulture, $"/ {session.PageCount}");
        var pageList = _pageList();
        if (selected >= 0 && selected < pageList.Items.Count)
        {
            pageList.SelectedIndex = selected;
        }

        SyncBookmark(selected + FirstPage);
        _pageField.IsEnabled = true;
        _save.IsEnabled = true;
        EndRefresh();
    }

    internal void ClearDocumentChrome()
    {
        _pageNumber = 0;
        _pageField.Text = string.Empty;
        _pageLabel.Text = string.Empty;
        _pageField.IsEnabled = false;
        _save.IsEnabled = false;
        SyncRenderMode();
    }

    internal void SyncRenderMode()
    {
        if (_layout.FocusSession is not DocumentSession session)
        {
            _renderMode.Content = string.Empty;
            return;
        }

        _renderMode.Content = session.VectorMode ? VectorLabel : BitmapLabel;
    }

    private void SyncBookmark(int visualPage)
    {
        var tree = _bookmarkTree();
        if (tree.SelectedItem is TreeViewItem current && current.Tag is int page && page == visualPage)
        {
            return;
        }

        if (FindPage(tree, visualPage) is TreeViewItem item)
        {
            item.IsSelected = true;
        }
    }

    private static TreeViewItem? FindPage(ItemsControl parent, int visualPage)
    {
        foreach (var entry in parent.Items)
        {
            if (entry is not TreeViewItem item)
            {
                continue;
            }

            if (item.Tag is int page && page == visualPage)
            {
                return item;
            }

            if (FindPage(item, visualPage) is TreeViewItem nested)
            {
                return nested;
            }
        }

        return null;
    }

    internal bool TrySelectedBookmark(object? selected, out int identity)
    {
        identity = 0;
        if (Refreshing || selected is not TreeViewItem item || item.Tag is not int page)
        {
            return false;
        }

        if (_layout.FocusSession is not DocumentSession session || page < FirstPage || page > session.PageCount)
        {
            return false;
        }

        identity = session.IdentityAt(page - FirstPage);
        return true;
    }

    internal bool TryTypedPage(out int identity)
    {
        identity = 0;
        if (Refreshing || _layout.FocusSession is not DocumentSession session || _pageNumber < FirstPage)
        {
            return false;
        }

        var text = PageNumberText(_pageField.Text);
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page)
            || page < FirstPage
            || page > session.PageCount)
        {
            _pageField.Text = (session.IndexOf(_pageNumber) + FirstPage).ToString(CultureInfo.InvariantCulture);
            return false;
        }

        identity = session.IdentityAt(page - FirstPage);
        return identity != _pageNumber;
    }

    internal bool ShowPage(int page)
    {
        if (_layout.FocusSession is not DocumentSession session || page < FirstPage || page > session.PageCount)
        {
            return false;
        }

        if (page == _pageNumber && !_layout.IsContinuous)
        {
            return false;
        }

        return _layout.Show(session, page);
    }

    private static string PageNumberText(string text)
    {
        var trimmed = text.Trim();
        var slash = trimmed.IndexOf('/');
        return slash < 0 ? trimmed : trimmed[..slash].Trim();
    }
}
