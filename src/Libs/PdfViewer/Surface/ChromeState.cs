using System.Windows.Controls;

namespace PdfViewer;

internal sealed class ChromeState
{
    private const int FirstPage = 1;

    private readonly Button _oneFullPage;
    private readonly Button _scrollingPages;
    private readonly MenuItem _fitWidth;
    private readonly Button _splitVertical;
    private readonly Button _splitHorizontal;
    private readonly Button _unsplit;
    private readonly Button _selectText;
    private readonly Button _zoomTool;
    private readonly Button _firstPage;
    private readonly Button _previousPage;
    private readonly Button _nextPage;
    private readonly Button _lastPage;
    private readonly Button _previousView;
    private readonly Button _nextView;
    private readonly DocumentPaneLayout _layout;
    private bool _subscribed;

    public ChromeState(
        Button oneFullPage,
        Button scrollingPages,
        MenuItem fitWidth,
        Button splitVertical,
        Button splitHorizontal,
        Button unsplit,
        Button selectText,
        Button zoomTool,
        Button firstPage,
        Button previousPage,
        Button nextPage,
        Button lastPage,
        Button previousView,
        Button nextView,
        DocumentPaneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(oneFullPage);
        ArgumentNullException.ThrowIfNull(scrollingPages);
        ArgumentNullException.ThrowIfNull(fitWidth);
        ArgumentNullException.ThrowIfNull(splitVertical);
        ArgumentNullException.ThrowIfNull(splitHorizontal);
        ArgumentNullException.ThrowIfNull(unsplit);
        ArgumentNullException.ThrowIfNull(selectText);
        ArgumentNullException.ThrowIfNull(zoomTool);
        ArgumentNullException.ThrowIfNull(firstPage);
        ArgumentNullException.ThrowIfNull(previousPage);
        ArgumentNullException.ThrowIfNull(nextPage);
        ArgumentNullException.ThrowIfNull(lastPage);
        ArgumentNullException.ThrowIfNull(previousView);
        ArgumentNullException.ThrowIfNull(nextView);
        ArgumentNullException.ThrowIfNull(layout);
        _oneFullPage = oneFullPage;
        _scrollingPages = scrollingPages;
        _fitWidth = fitWidth;
        _splitVertical = splitVertical;
        _splitHorizontal = splitHorizontal;
        _unsplit = unsplit;
        _selectText = selectText;
        _zoomTool = zoomTool;
        _firstPage = firstPage;
        _previousPage = previousPage;
        _nextPage = nextPage;
        _lastPage = lastPage;
        _previousView = previousView;
        _nextView = nextView;
        _layout = layout;
        Apply(false, false);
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

    internal void Apply(bool hasSession, bool isSplit)
    {
        _oneFullPage.IsEnabled = hasSession;
        _scrollingPages.IsEnabled = hasSession;
        _fitWidth.IsEnabled = hasSession;
        _splitVertical.IsEnabled = hasSession;
        _splitHorizontal.IsEnabled = hasSession;
        _unsplit.IsEnabled = hasSession && isSplit;
        _selectText.IsEnabled = hasSession;
        _zoomTool.IsEnabled = hasSession;
        _previousView.IsEnabled = hasSession;
        _nextView.IsEnabled = hasSession;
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

    private void OnChromeChanged(object? sender, EventArgs e)
    {
        Apply(_layout.FocusSession is not null, _layout.IsSplit);
    }
}
