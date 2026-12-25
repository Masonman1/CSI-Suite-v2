using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class ChromeNavigationSync : IDisposable
{
    private const int FirstPage = 1;

    private readonly TextBox _pageField;
    private readonly TextBlock _pageLabel;
    private readonly Button _firstPage;
    private readonly Button _previousPage;
    private readonly Button _nextPage;
    private readonly Button _lastPage;
    private readonly ListBox _pageList;
    private readonly TreeView _bookmarks;
    private readonly MenuItem _save;
    private readonly Button _selectText;
    private readonly Button _zoomTool;
    private readonly Button _oneFullPage;
    private readonly Button _scrollingPages;
    private readonly Button _splitVertical;
    private readonly Button _splitHorizontal;
    private readonly Button _unsplit;
    private readonly Button _previousView;
    private readonly Button _nextView;
    private readonly Func<DocumentSession?> _session;
    private readonly Func<int> _focusNumber;
    private readonly Action _exitToIdle;
    private readonly Action<int> _showPage;
    private int _pageNumber;
    private bool _disposed;

    public ChromeNavigationSync(
        TextBox pageField,
        TextBlock pageLabel,
        Button firstPage,
        Button previousPage,
        Button nextPage,
        Button lastPage,
        ListBox pageList,
        TreeView bookmarks,
        MenuItem save,
        Button selectText,
        Button zoomTool,
        Button oneFullPage,
        Button scrollingPages,
        Button splitVertical,
        Button splitHorizontal,
        Button unsplit,
        Button previousView,
        Button nextView,
        Func<DocumentSession?> session,
        Func<int> focusNumber,
        Action exitToIdle,
        Action<int> showPage)
    {
        ArgumentNullException.ThrowIfNull(pageField);
        ArgumentNullException.ThrowIfNull(pageLabel);
        ArgumentNullException.ThrowIfNull(firstPage);
        ArgumentNullException.ThrowIfNull(previousPage);
        ArgumentNullException.ThrowIfNull(nextPage);
        ArgumentNullException.ThrowIfNull(lastPage);
        ArgumentNullException.ThrowIfNull(pageList);
        ArgumentNullException.ThrowIfNull(bookmarks);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(selectText);
        ArgumentNullException.ThrowIfNull(zoomTool);
        ArgumentNullException.ThrowIfNull(oneFullPage);
        ArgumentNullException.ThrowIfNull(scrollingPages);
        ArgumentNullException.ThrowIfNull(splitVertical);
        ArgumentNullException.ThrowIfNull(splitHorizontal);
        ArgumentNullException.ThrowIfNull(unsplit);
        ArgumentNullException.ThrowIfNull(previousView);
        ArgumentNullException.ThrowIfNull(nextView);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(focusNumber);
        ArgumentNullException.ThrowIfNull(exitToIdle);
        ArgumentNullException.ThrowIfNull(showPage);
        _pageField = pageField;
        _pageLabel = pageLabel;
        _firstPage = firstPage;
        _previousPage = previousPage;
        _nextPage = nextPage;
        _lastPage = lastPage;
        _pageList = pageList;
        _bookmarks = bookmarks;
        _save = save;
        _selectText = selectText;
        _zoomTool = zoomTool;
        _oneFullPage = oneFullPage;
        _scrollingPages = scrollingPages;
        _splitVertical = splitVertical;
        _splitHorizontal = splitHorizontal;
        _unsplit = unsplit;
        _previousView = previousView;
        _nextView = nextView;
        _session = session;
        _focusNumber = focusNumber;
        _exitToIdle = exitToIdle;
        _showPage = showPage;
        _pageField.LostFocus += OnPageField;
        _pageField.KeyDown += OnPageFieldKey;
        _bookmarks.SelectedItemChanged += OnBookmarkSelected;
    }

    internal int PageNumber => _pageNumber;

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
        var page = _focusNumber();
        if (_session() is not DocumentSession session || page < FirstPage)
        {
            return;
        }

        _pageNumber = page;
        BeginRefresh();
        var selected = session.IndexOf(page);
        _pageField.Text = (selected + FirstPage).ToString(CultureInfo.InvariantCulture);
        _pageLabel.Text = string.Create(CultureInfo.InvariantCulture, $"/ {session.PageCount}");
        if (selected >= 0 && selected < _pageList.Items.Count)
        {
            _pageList.SelectedIndex = selected;
        }

        var hasPrevious = selected > 0;
        var hasNext = selected >= 0 && selected < session.PageCount - 1;
        _firstPage.IsEnabled = hasPrevious;
        _previousPage.IsEnabled = hasPrevious;
        _nextPage.IsEnabled = hasNext;
        _lastPage.IsEnabled = hasNext;
        _pageField.IsEnabled = true;
        _save.IsEnabled = true;
        EndRefresh();
    }

    internal void EnableNavigation()
    {
        _selectText.IsEnabled = true;
        _zoomTool.IsEnabled = true;
        _oneFullPage.IsEnabled = true;
        _scrollingPages.IsEnabled = true;
        _splitVertical.IsEnabled = true;
        _splitHorizontal.IsEnabled = true;
        _unsplit.IsEnabled = true;
        _previousView.IsEnabled = true;
        _nextView.IsEnabled = true;
    }

    internal void ClearDocumentChrome()
    {
        _pageNumber = 0;
        _pageField.Text = string.Empty;
        _pageLabel.Text = string.Empty;
        _pageField.IsEnabled = false;
        _save.IsEnabled = false;
        _firstPage.IsEnabled = false;
        _previousPage.IsEnabled = false;
        _nextPage.IsEnabled = false;
        _lastPage.IsEnabled = false;
        _selectText.IsEnabled = false;
        _zoomTool.IsEnabled = false;
        _oneFullPage.IsEnabled = false;
        _scrollingPages.IsEnabled = false;
        _splitVertical.IsEnabled = false;
        _splitHorizontal.IsEnabled = false;
        _unsplit.IsEnabled = false;
        _previousView.IsEnabled = false;
        _nextView.IsEnabled = false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pageField.LostFocus -= OnPageField;
        _pageField.KeyDown -= OnPageFieldKey;
        _bookmarks.SelectedItemChanged -= OnBookmarkSelected;
    }

    private void OnPageFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        _exitToIdle();
        ApplyPageField();
        e.Handled = true;
    }

    private void OnPageField(object sender, RoutedEventArgs e)
    {
        _exitToIdle();
        ApplyPageField();
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (Refreshing || e.NewValue is not TreeViewItem item || item.Tag is not int page)
        {
            return;
        }

        if (_session() is not DocumentSession session || page < FirstPage || page > session.PageCount)
        {
            return;
        }

        _exitToIdle();
        _showPage(session.IdentityAt(page - FirstPage));
    }

    private void ApplyPageField()
    {
        if (Refreshing || _session() is not DocumentSession session || _pageNumber < FirstPage)
        {
            return;
        }

        var text = PageNumberText(_pageField.Text);
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page)
            || page < FirstPage
            || page > session.PageCount)
        {
            _pageField.Text = (session.IndexOf(_pageNumber) + FirstPage).ToString(CultureInfo.InvariantCulture);
            return;
        }

        var identity = session.IdentityAt(page - FirstPage);
        if (identity == _pageNumber)
        {
            return;
        }

        _showPage(identity);
    }

    private static string PageNumberText(string text)
    {
        var trimmed = text.Trim();
        var slash = trimmed.IndexOf('/');
        return slash < 0 ? trimmed : trimmed[..slash].Trim();
    }
}
