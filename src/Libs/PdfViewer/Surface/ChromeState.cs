using System.Windows.Controls;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class ChromeState
{
    private const int FirstPage = 1;

    private readonly Button _singlePage;
    private readonly Button _scrollingPages;
    private readonly MenuItem _fitWidth;
    private readonly MenuItem _extractPages;
    private readonly MenuItem _splitDocument;
    private readonly Button _splitVertical;
    private readonly Button _splitHorizontal;
    private readonly Button _autoFit;
    private readonly Button _selectText;
    private readonly Button _zoomTool;
    private readonly Button _firstPage;
    private readonly Button _previousPage;
    private readonly Button _nextPage;
    private readonly Button _lastPage;
    private readonly Button _previousView;
    private readonly Button _nextView;
    private readonly Button _renderMode;
    private readonly Button _bookmarkNew;
    private readonly Button _bookmarkRename;
    private readonly Button _bookmarkDelete;
    private readonly Button _bookmarkMoveUp;
    private readonly Button _bookmarkMoveDown;
    private readonly Button _bookmarkIndent;
    private readonly Button _bookmarkOutdent;
    private readonly Button _bookmarkSetDestination;
    private readonly Func<TreeView> _bookmarkTree;
    private readonly DocumentPaneLayout _layout;
    private bool _subscribed;

    [SuppressMessage("NDepend", "ND1004:AvoidMethodsWithTooManyParameters", Justification = "distinct injected chrome controls and layout.")]
    public ChromeState(
        Button singlePage,
        Button scrollingPages,
        MenuItem fitWidth,
        MenuItem extractPages,
        MenuItem splitDocument,
        Button splitVertical,
        Button splitHorizontal,
        Button autoFit,
        Button selectText,
        Button zoomTool,
        Button firstPage,
        Button previousPage,
        Button nextPage,
        Button lastPage,
        Button previousView,
        Button nextView,
        Button renderMode,
        Button bookmarkNew,
        Button bookmarkRename,
        Button bookmarkDelete,
        Button bookmarkMoveUp,
        Button bookmarkMoveDown,
        Button bookmarkIndent,
        Button bookmarkOutdent,
        Button bookmarkSetDestination,
        Func<TreeView> bookmarkTree,
        DocumentPaneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(singlePage);
        ArgumentNullException.ThrowIfNull(scrollingPages);
        ArgumentNullException.ThrowIfNull(fitWidth);
        ArgumentNullException.ThrowIfNull(extractPages);
        ArgumentNullException.ThrowIfNull(splitDocument);
        ArgumentNullException.ThrowIfNull(splitVertical);
        ArgumentNullException.ThrowIfNull(splitHorizontal);
        ArgumentNullException.ThrowIfNull(autoFit);
        ArgumentNullException.ThrowIfNull(selectText);
        ArgumentNullException.ThrowIfNull(zoomTool);
        ArgumentNullException.ThrowIfNull(firstPage);
        ArgumentNullException.ThrowIfNull(previousPage);
        ArgumentNullException.ThrowIfNull(nextPage);
        ArgumentNullException.ThrowIfNull(lastPage);
        ArgumentNullException.ThrowIfNull(previousView);
        ArgumentNullException.ThrowIfNull(nextView);
        ArgumentNullException.ThrowIfNull(renderMode);
        ArgumentNullException.ThrowIfNull(bookmarkNew);
        ArgumentNullException.ThrowIfNull(bookmarkRename);
        ArgumentNullException.ThrowIfNull(bookmarkDelete);
        ArgumentNullException.ThrowIfNull(bookmarkMoveUp);
        ArgumentNullException.ThrowIfNull(bookmarkMoveDown);
        ArgumentNullException.ThrowIfNull(bookmarkIndent);
        ArgumentNullException.ThrowIfNull(bookmarkOutdent);
        ArgumentNullException.ThrowIfNull(bookmarkSetDestination);
        ArgumentNullException.ThrowIfNull(bookmarkTree);
        ArgumentNullException.ThrowIfNull(layout);
        _singlePage = singlePage;
        _scrollingPages = scrollingPages;
        _fitWidth = fitWidth;
        _extractPages = extractPages;
        _splitDocument = splitDocument;
        _splitVertical = splitVertical;
        _splitHorizontal = splitHorizontal;
        _autoFit = autoFit;
        _selectText = selectText;
        _zoomTool = zoomTool;
        _firstPage = firstPage;
        _previousPage = previousPage;
        _nextPage = nextPage;
        _lastPage = lastPage;
        _previousView = previousView;
        _nextView = nextView;
        _renderMode = renderMode;
        _bookmarkNew = bookmarkNew;
        _bookmarkRename = bookmarkRename;
        _bookmarkDelete = bookmarkDelete;
        _bookmarkMoveUp = bookmarkMoveUp;
        _bookmarkMoveDown = bookmarkMoveDown;
        _bookmarkIndent = bookmarkIndent;
        _bookmarkOutdent = bookmarkOutdent;
        _bookmarkSetDestination = bookmarkSetDestination;
        _bookmarkTree = bookmarkTree;
        _layout = layout;
        Apply(false);
    }

    internal void Subscribe()
    {
        if (_subscribed)
        {
            return;
        }

        _subscribed = true;
        _layout.SplitChanged += OnChromeChanged;
        _layout.FocusChanged += OnChromeChanged;
        _layout.PageChanged += OnChromeChanged;
    }

    internal void Unsubscribe()
    {
        if (!_subscribed)
        {
            return;
        }

        _subscribed = false;
        _layout.SplitChanged -= OnChromeChanged;
        _layout.FocusChanged -= OnChromeChanged;
        _layout.PageChanged -= OnChromeChanged;
    }

    internal void Apply(bool hasSession)
    {
        _singlePage.IsEnabled = hasSession;
        _scrollingPages.IsEnabled = hasSession;
        _fitWidth.IsEnabled = hasSession;
        _extractPages.IsEnabled = hasSession;
        _splitDocument.IsEnabled = hasSession
            && _layout.FocusSession is DocumentSession splitSession
            && splitSession.HasPath;
        _splitVertical.IsEnabled = hasSession;
        _splitHorizontal.IsEnabled = hasSession;
        _autoFit.IsEnabled = hasSession;
        _selectText.IsEnabled = hasSession;
        _zoomTool.IsEnabled = hasSession;
        _previousView.IsEnabled = hasSession;
        _nextView.IsEnabled = hasSession;
        _renderMode.IsEnabled = hasSession;
        ApplyBookmarks(hasSession);
        if (!hasSession || _layout.FocusSession is not DocumentSession session || _layout.FocusNumber < FirstPage)
        {
            _firstPage.IsEnabled = false;
            _previousPage.IsEnabled = false;
            _nextPage.IsEnabled = false;
            _lastPage.IsEnabled = false;
            return;
        }

        var selected = session.IndexOf(_layout.FocusNumber);
        var hasPrevious = selected > 0;
        var hasNext = selected >= 0 && selected < session.PageCount - 1;
        _firstPage.IsEnabled = hasPrevious;
        _previousPage.IsEnabled = hasPrevious;
        _nextPage.IsEnabled = hasNext;
        _lastPage.IsEnabled = hasNext;
    }

    internal void ApplyBookmarks()
    {
        ApplyBookmarks(_layout.FocusSession is not null);
    }

    private void ApplyBookmarks(bool hasSession)
    {
        var selected = _bookmarkTree().SelectedItem as TreeViewItem;
        var index = -1;
        var count = 0;
        var nested = false;
        if (selected is not null && ItemsControl.ItemsControlFromItemContainer(selected) is ItemsControl parent)
        {
            index = parent.Items.IndexOf(selected);
            count = parent.Items.Count;
            nested = parent is TreeViewItem;
        }

        var hasSelection = selected is not null && index >= 0;
        _bookmarkNew.IsEnabled = hasSession;
        _bookmarkRename.IsEnabled = hasSelection;
        _bookmarkDelete.IsEnabled = hasSelection;
        _bookmarkMoveUp.IsEnabled = hasSelection && index > 0;
        _bookmarkMoveDown.IsEnabled = hasSelection && index >= 0 && index < count - 1;
        _bookmarkIndent.IsEnabled = hasSelection && index > 0;
        _bookmarkOutdent.IsEnabled = hasSelection && nested;
        _bookmarkSetDestination.IsEnabled = hasSelection && hasSession;
    }

    private void OnChromeChanged(object? sender, EventArgs e)
    {
        Apply(_layout.FocusSession is not null);
    }
}
