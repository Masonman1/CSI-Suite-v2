using System.Windows.Controls;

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
    private readonly DocumentPaneLayout _layout;
    private bool _subscribed;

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
        Apply(_layout.FocusSession is not null);
    }
}
