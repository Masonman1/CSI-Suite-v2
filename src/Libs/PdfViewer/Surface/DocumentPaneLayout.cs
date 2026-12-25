using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Common.Core;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class DocumentPaneLayout : IDisposable
{
    private const int FirstPage = 1;

    private readonly Grid _grid;
    private readonly UIPersistence _persistence;
    private readonly DocumentSessions _documents;
    private readonly double _splitterSize;
    private readonly Brush _splitterBrush;
    private DocumentPane? _primary;
    private DocumentPane? _second;
    private DocumentPane? _focus;
    private Task _secondSave = Task.CompletedTask;
    private double _splitRatio;
    private bool _splitVertical = true;
    private bool _disposed;

    public DocumentPaneLayout(
        Grid grid,
        Grid primaryRoot,
        SurfacePageView primaryPage,
        UIPersistence persistence,
        DocumentSessions documents,
        double splitRatio,
        double splitterSize,
        Brush splitterBrush)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primaryRoot);
        ArgumentNullException.ThrowIfNull(primaryPage);
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(splitterBrush);
        _grid = grid;
        _persistence = persistence;
        _documents = documents;
        _splitRatio = splitRatio;
        _splitterSize = splitterSize;
        _splitterBrush = splitterBrush;
        _primary = new DocumentPane(primaryRoot, primaryPage, new DocumentViewPersistence(_persistence, DocumentViewPersistence.Primary));
        Wire(_primary);
        _focus = _primary;
    }

    internal event Action<int, PageSurface>? Attach;

    internal event Action<string>? Report;

    internal event EventHandler? Activated;

    internal event EventHandler? PageChanged;

    internal event EventHandler? SelectionChanged;

    internal event EventHandler? DrawCaptureLost;

    internal event EventHandler? EditorEscape;

    internal event EventHandler? SessionChanged;

    internal event EventHandler<DocumentSession>? TabClosed;

    internal Task SecondSave => _secondSave;

    internal DocumentSession? FocusSession => _focus?.Session;

    internal int FocusNumber => _focus?.Number ?? 0;

    internal bool IsContinuous => _focus?.View.Mode == DocumentViewMode.Continuous;

    internal bool IsEditing => _focus?.IsEditing == true;

    internal bool IsSplit => _second is not null;

    internal void SetSplitRatio(double ratio)
    {
        _splitRatio = ratio;
    }

    internal bool Split(bool vertical)
    {
        if (_focus?.Session is not DocumentSession session || _focus is null || _primary is null)
        {
            return false;
        }

        if (_second is null)
        {
            _second = CreatePane();
            _grid.Children.Add(_second.Root);
            foreach (var open in _documents.Items)
            {
                _second.AddTab(open);
            }

            _second.Show(session, _focus.Number, record: true);
            _focus = _second;
        }

        LayoutSplit(vertical);
        return true;
    }

    internal void CloseSplit()
    {
        if (_second is null || _primary is null)
        {
            return;
        }

        Unwire(_second);
        CaptureSplitRatio();
        if (DocumentSplitLayout.Find(_grid) is GridSplitter splitter)
        {
            splitter.DragCompleted -= OnSplitSplitterDragCompleted;
        }

        _secondSave = SavePaneAsync(_second);
        _second.Reset();
        _grid.Children.Remove(_second.Root);
        DocumentSplitLayout.Hide(_grid, _primary.Root);
        _second = null;
        if (_focus != _primary)
        {
            _focus = _primary;
        }

        FinishUndisplayed();
    }

    internal void FinishRemaining()
    {
        foreach (var session in Registered())
        {
            Finish(session);
        }
    }

    internal void Finish(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Forget(session);
        _documents.Remove(session);
        session.Dispose();
    }

    internal void ShowRemaining()
    {
        var pane = _focus ?? _primary;
        if (pane is null || pane.Session is DocumentSession)
        {
            return;
        }

        if (pane.SessionAt(0) is DocumentSession session)
        {
            pane.Select(session);
            return;
        }

        SessionChanged?.Invoke(pane, EventArgs.Empty);
    }

    internal double CurrentSplitRatio()
    {
        CaptureSplitRatio();
        return _splitRatio;
    }

    internal bool IsFocus(object? sender)
    {
        return ReferenceEquals(sender, _focus);
    }

    internal bool Focus(object? sender)
    {
        if (sender is not DocumentPane pane)
        {
            return false;
        }

        if (_primary != pane)
        {
            _primary?.CommitOpenEditor();
        }

        if (_second != pane)
        {
            _second?.CommitOpenEditor();
        }

        if (pane == _focus)
        {
            return false;
        }

        _focus = pane;
        return true;
    }

    internal void ZoomIn()
    {
        _focus?.ZoomIn();
    }

    internal void ZoomOut()
    {
        _focus?.ZoomOut();
    }

    internal void FitWidth()
    {
        if (_focus?.Session is DocumentSession session)
        {
            _focus.FitWidth(session);
        }
    }

    internal void FocusPage()
    {
        _focus?.FocusPage();
    }

    internal void ShowOneFullPage()
    {
        if (_focus?.Session is not DocumentSession session)
        {
            return;
        }

        if (_focus.View.Mode == DocumentViewMode.Continuous)
        {
            _focus.SetMode(session, DocumentViewMode.SinglePage);
        }

        _focus.ShowFitted(session);
        _focus.FocusPage();
    }

    internal void ToggleScrollingPages()
    {
        if (_focus?.Session is not DocumentSession)
        {
            return;
        }

        _focus.ToggleMode();
        _focus.FocusPage();
    }

    internal bool TryPreviousView(out Position state)
    {
        state = default;
        if (_focus is not DocumentPane pane || pane.Session is not DocumentSession)
        {
            return false;
        }

        return pane.History.TryPrevious(out state);
    }

    internal bool TryNextView(out Position state)
    {
        state = default;
        if (_focus is not DocumentPane pane || pane.Session is not DocumentSession)
        {
            return false;
        }

        return pane.History.TryNext(out state);
    }

    internal void RestoreView(Position state)
    {
        if (_focus is not DocumentPane pane || pane.Session is not DocumentSession session)
        {
            return;
        }

        pane.Restore(session, state);
        pane.FocusPage();
    }

    internal void RefreshContinuous()
    {
        if (_focus?.Session is DocumentSession ordered && _focus.View.Mode == DocumentViewMode.Continuous)
        {
            _focus.SetMode(ordered, DocumentViewMode.Continuous);
        }
    }

    internal bool Show(DocumentSession session, int page)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_focus is not DocumentPane pane)
        {
            return false;
        }

        pane.Show(session, page, record: true);
        return true;
    }

    internal async Task OpenDocumentAsync(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var pane = _focus ?? _primary;
        pane?.Select(session);
        if (pane is not null)
        {
            await pane.Ready;
            pane.History.Clear();
            pane.History.Push(pane.Read());
        }
    }

    internal void CommitOpenEditors()
    {
        _primary?.CommitOpenEditor();
        _second?.CommitOpenEditor();
    }

    internal void EachShown(Action<PageSurface> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_primary is DocumentPane primary && primary.Session is DocumentSession primarySession && primary.Number >= FirstPage)
        {
            action(primarySession.Page(primary.Number));
        }

        if (_second is DocumentPane second && second.Session is DocumentSession secondSession && second.Number >= FirstPage)
        {
            action(secondSession.Page(second.Number));
        }
    }

    internal void AttachShown()
    {
        _primary?.AttachShown();
        _second?.AttachShown();
    }

    internal void SetFragments(DocumentSession session, int page, IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(fragments);
        if (_primary is DocumentPane primary && ReferenceEquals(primary.Session, session) && primary.Number == page)
        {
            primary.Page.SetFragments(fragments);
        }

        if (_second is DocumentPane second && ReferenceEquals(second.Session, session) && second.Number == page)
        {
            second.Page.SetFragments(fragments);
        }
    }

    internal DocumentSession? SessionOf(PageSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (_primary?.Session is DocumentSession primary && Owns(primary, surface))
        {
            return primary;
        }

        if (_second?.Session is DocumentSession second && Owns(second, surface))
        {
            return second;
        }

        return null;
    }

    internal PageSurface? CurrentPage()
    {
        if (_focus?.Session is DocumentSession session && _focus.Number >= FirstPage && _focus.Number <= session.PageCount)
        {
            return session.Page(_focus.Number);
        }

        return null;
    }

    internal void ApplyTools(bool hand, bool select, bool text, bool zoom)
    {
        _primary?.ApplyTools(hand, select, text, zoom);
        _second?.ApplyTools(hand, select, text, zoom);
    }

    internal string SelectedText()
    {
        return _focus?.SelectedText() ?? string.Empty;
    }

    internal void SetSpace(bool down)
    {
        _primary?.SetSpace(down);
        _second?.SetSpace(down);
    }

    internal async Task SaveViewsAsync()
    {
        if (_primary is not null)
        {
            await _primary.SaveAsync();
        }

        if (_second is not null)
        {
            await _second.SaveAsync();
        }
    }

    internal void AddTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _primary?.AddTab(session);
        _second?.AddTab(session);
    }

    private bool HasTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_primary?.HasTab(session) == true)
        {
            return true;
        }

        return _second?.HasTab(session) == true;
    }

    private void FinishUndisplayed()
    {
        foreach (var session in Registered())
        {
            if (!HasTab(session))
            {
                Finish(session);
            }
        }
    }

    private DocumentSession[] Registered()
    {
        var items = _documents.Items;
        var copy = new DocumentSession[items.Count];
        for (var index = 0; index < items.Count; index++)
        {
            copy[index] = items[index];
        }

        return copy;
    }

    private void Forget(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _primary?.Forget(session);
        _second?.Forget(session);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_primary is not null)
        {
            Unwire(_primary);
        }

        if (_second is not null)
        {
            Unwire(_second);
        }
    }

    private DocumentPane CreatePane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        var pane = new DocumentPane(root, page, new DocumentViewPersistence(_persistence, DocumentViewPersistence.Second));
        Wire(pane);
        return pane;
    }

    private void Wire(DocumentPane pane)
    {
        pane.Attach = OnAttach;
        pane.Report = OnReport;
        pane.Activated += OnPaneActivated;
        pane.PageChanged += OnPageChanged;
        pane.SelectionChanged += OnSelectionChanged;
        pane.DrawCaptureLost += OnDrawCaptureLost;
        pane.EditorEscape += OnEditorEscape;
        pane.SessionChanged += OnSessionChanged;
        pane.TabClosed += OnTabClosed;
    }

    private void Unwire(DocumentPane pane)
    {
        pane.Attach = null;
        pane.Report = null;
        pane.Activated -= OnPaneActivated;
        pane.PageChanged -= OnPageChanged;
        pane.SelectionChanged -= OnSelectionChanged;
        pane.DrawCaptureLost -= OnDrawCaptureLost;
        pane.EditorEscape -= OnEditorEscape;
        pane.SessionChanged -= OnSessionChanged;
        pane.TabClosed -= OnTabClosed;
    }

    private void OnAttach(int page, PageSurface surface)
    {
        Attach?.Invoke(page, surface);
    }

    private void OnReport(string message)
    {
        Report?.Invoke(message);
    }

    private void OnPaneActivated(object? sender, EventArgs e)
    {
        Activated?.Invoke(sender, e);
    }

    private void OnPageChanged(object? sender, EventArgs e)
    {
        PageChanged?.Invoke(sender, e);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        SelectionChanged?.Invoke(sender, e);
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        DrawCaptureLost?.Invoke(sender, e);
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        EditorEscape?.Invoke(sender, e);
    }

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        SessionChanged?.Invoke(sender, e);
    }

    private void OnTabClosed(object? sender, DocumentSession session)
    {
        if (!HasTab(session))
        {
            Finish(session);
        }

        TabClosed?.Invoke(sender, session);
    }

    private void LayoutSplit(bool vertical)
    {
        if (_primary is null || _second is null)
        {
            return;
        }

        if (DocumentSplitLayout.Find(_grid) is not null)
        {
            CaptureSplitRatio();
        }

        _splitVertical = vertical;
        DocumentSplitLayout.Show(
            _grid,
            _primary.Root,
            _second.Root,
            vertical,
            _splitRatio,
            _splitterSize,
            _splitterBrush);
        if (DocumentSplitLayout.Find(_grid) is GridSplitter splitter)
        {
            splitter.DragCompleted -= OnSplitSplitterDragCompleted;
            splitter.DragCompleted += OnSplitSplitterDragCompleted;
        }
    }

    private void OnSplitSplitterDragCompleted(object sender, DragCompletedEventArgs e)
    {
        CaptureSplitRatio();
        LayoutSplit(_splitVertical);
    }

    private void CaptureSplitRatio()
    {
        if (_primary is null || _second is null)
        {
            return;
        }

        _splitRatio = DocumentSplitLayout.ReadRatio(_grid, _primary.Root, _second.Root, _splitVertical, _splitRatio);
    }

    private async Task SavePaneAsync(DocumentPane pane)
    {
        try
        {
            await pane.SaveAsync();
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Report?.Invoke(ex.Message);
        }
    }

    private static bool Owns(DocumentSession session, PageSurface surface)
    {
        foreach (var pair in session.Pages)
        {
            if (ReferenceEquals(pair.Value, surface))
            {
                return true;
            }
        }

        return false;
    }
}
