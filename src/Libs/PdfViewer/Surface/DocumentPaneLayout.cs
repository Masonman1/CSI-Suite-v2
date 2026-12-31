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
    private readonly Action<string> _report;
    private DocumentPane? _primary;
    private DocumentPane? _second;
    private DocumentPane? _focus;
    private Task _secondSave = Task.CompletedTask;
    private double _splitRatio;
    private ChromeViewMode _mode = ChromeViewMode.SinglePage;
    private bool _closingEmptySplit;
    private bool _opening;
    private bool _closingTab;
    private bool _disposed;

    public DocumentPaneLayout(
        Grid grid,
        Grid primaryRoot,
        SurfacePageView primaryPage,
        UIPersistence persistence,
        DocumentSessions documents,
        double splitRatio,
        double splitterSize,
        Brush splitterBrush,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primaryRoot);
        ArgumentNullException.ThrowIfNull(primaryPage);
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(splitterBrush);
        ArgumentNullException.ThrowIfNull(report);
        _grid = grid;
        _persistence = persistence;
        _documents = documents;
        _splitRatio = splitRatio;
        _splitterSize = splitterSize;
        _splitterBrush = splitterBrush;
        _report = report;
        _primary = new DocumentPane(primaryRoot, primaryPage, new DocumentViewPersistence(_persistence, DocumentViewPersistence.Primary));
        Wire(_primary);
        _focus = _primary;
    }

    internal event Action<DocumentPane>? PaneOpened;

    internal event Action<DocumentPane>? PaneClosed;

    internal event EventHandler? SessionChanged;

    internal event EventHandler<DocumentSession>? TabClosed;

    internal event EventHandler? SplitChanged;

    internal event EventHandler? FocusChanged;

    internal event EventHandler? PageChanged;

    internal event EventHandler? ViewChanged;

    internal void PublishOpened()
    {
        if (_primary is DocumentPane primary)
        {
            PaneOpened?.Invoke(primary);
        }

        if (_second is DocumentPane second)
        {
            PaneOpened?.Invoke(second);
        }
    }

    internal Task SecondSave => _secondSave;

    internal DocumentSession? FocusSession => _focus?.Session;

    internal int FocusNumber => _focus?.Number ?? 0;

    internal ChromeViewMode Mode => _mode;

    internal bool IsContinuous => _mode == ChromeViewMode.Continuous;

    internal bool IsEditing => _focus?.IsEditing == true;

    internal bool IsSplit => _mode is ChromeViewMode.SplitHorizontal or ChromeViewMode.SplitVertical;

    internal bool IsSplitVertical => _mode == ChromeViewMode.SplitVertical;

    internal void SetSplitRatio(double ratio)
    {
        _splitRatio = ratio;
    }

    internal bool ApplyMode(ChromeViewMode mode)
    {
        if (_primary is null)
        {
            return false;
        }

        if (mode is ChromeViewMode.SplitHorizontal or ChromeViewMode.SplitVertical)
        {
            if (_focus?.Session is not DocumentSession)
            {
                return false;
            }
        }
        else if (mode is ChromeViewMode.Continuous
            && _focus?.Session is not DocumentSession
            && _primary.Session is not DocumentSession)
        {
            return false;
        }

        if (mode is ChromeViewMode.SplitHorizontal or ChromeViewMode.SplitVertical)
        {
            if (!Split(mode == ChromeViewMode.SplitVertical))
            {
                return false;
            }

            _mode = mode;
            ApplyPaneMode(_primary, DocumentViewMode.SinglePage);
            SplitChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        if (_second is not null)
        {
            CloseSplit();
        }

        _mode = mode;
        ApplyPaneMode(
            _primary,
            mode == ChromeViewMode.Continuous ? DocumentViewMode.Continuous : DocumentViewMode.SinglePage);
        SplitChanged?.Invoke(this, EventArgs.Empty);
        FocusChanged?.Invoke(this, EventArgs.Empty);
        return true;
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
            PaneOpened?.Invoke(_second);
            _grid.Children.Add(_second.Root);
            foreach (var open in _documents.Items)
            {
                _second.AddTab(open);
            }

            _second.Show(session, _focus.Number, record: true);
            _focus = _second;
        }

        LayoutSplit(vertical);
        FocusChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void CloseSplit()
    {
        if (_second is null || _primary is null)
        {
            return;
        }

        PaneClosed?.Invoke(_second);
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
        FocusChanged?.Invoke(this, EventArgs.Empty);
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
        CloseEmptySplit();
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
        FocusChanged?.Invoke(this, EventArgs.Empty);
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

    private void Activate(object? sender, EventArgs e)
    {
        if (sender is not DocumentPane pane)
        {
            return;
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
            return;
        }

        _focus = pane;
        FocusPage();
        SessionChanged?.Invoke(pane, EventArgs.Empty);
        FocusChanged?.Invoke(this, EventArgs.Empty);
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
        if (_focus?.Session is not DocumentSession)
        {
            return;
        }

        _focus.ShowOneFullPage();
    }

    internal void ShowSinglePage()
    {
        ApplyMode(ChromeViewMode.SinglePage);
    }

    internal void ShowContinuous()
    {
        ApplyMode(ChromeViewMode.Continuous);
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
        if (_mode == ChromeViewMode.Continuous && _focus?.Session is DocumentSession ordered)
        {
            _focus.SetMode(ordered, DocumentViewMode.Continuous);
        }
    }

    internal bool ToggleRenderMode()
    {
        if (_focus?.Session is not DocumentSession session)
        {
            return false;
        }

        session.ToggleVectorMode();
        RefreshSession(session);
        return true;
    }

    private void RefreshSession(DocumentSession session)
    {
        if (_primary is DocumentPane primary && ReferenceEquals(primary.Session, session))
        {
            primary.RefreshPages();
        }

        if (_second is DocumentPane second && ReferenceEquals(second.Session, session))
        {
            second.RefreshPages();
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
        AddTab(session);
        var pane = _focus ?? _primary;
        _opening = true;
        try
        {
            pane?.Select(session);
            if (pane is not null)
            {
                await pane.Ready;
                pane.History.Clear();
                pane.History.Push(pane.Read());
            }

            FinishUndisplayed();
        }
        finally
        {
            _opening = false;
        }

        SessionChanged?.Invoke(pane ?? _focus ?? _primary, EventArgs.Empty);
        FocusChanged?.Invoke(this, EventArgs.Empty);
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
            primary.SetFragments(fragments);
        }

        if (_second is DocumentPane second && ReferenceEquals(second.Session, session) && second.Number == page)
        {
            second.SetFragments(fragments);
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

    private void AddTab(DocumentSession session)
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
            PaneClosed?.Invoke(_primary);
            Unwire(_primary);
            _primary.Reset();
        }

        if (_second is not null)
        {
            PaneClosed?.Invoke(_second);
            Unwire(_second);
            _second.Reset();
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
        pane.ReadPresentation = () => PresentationOf(pane);
        pane.SessionChanged += OnSessionChanged;
        pane.TabClosed += OnTabClosed;
        pane.PageChanged += OnPageChanged;
        pane.ViewChanged += OnViewChanged;
        pane.Activated += Activate;
    }

    private void Unwire(DocumentPane pane)
    {
        pane.ReadPresentation = null;
        pane.SessionChanged -= OnSessionChanged;
        pane.TabClosed -= OnTabClosed;
        pane.PageChanged -= OnPageChanged;
        pane.ViewChanged -= OnViewChanged;
        pane.Activated -= Activate;
    }

    private DocumentViewMode PresentationOf(DocumentPane pane)
    {
        if (ReferenceEquals(pane, _second) || _mode != ChromeViewMode.Continuous)
        {
            return DocumentViewMode.SinglePage;
        }

        return DocumentViewMode.Continuous;
    }

    private static void ApplyPaneMode(DocumentPane? pane, DocumentViewMode mode)
    {
        if (pane?.Session is DocumentSession session && pane.View.Mode != mode)
        {
            pane.SetMode(session, mode);
        }
    }

    private void OnPageChanged(object? sender, EventArgs e)
    {
        if (_opening || _closingTab)
        {
            return;
        }

        if (IsFocus(sender))
        {
            PageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (IsFocus(sender))
        {
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        if (_closingEmptySplit || _opening || _closingTab)
        {
            return;
        }

        if (sender is DocumentPane pane && IsSplit && pane.TabCount() == 0)
        {
            return;
        }

        SessionChanged?.Invoke(sender, e);
        if (IsFocus(sender))
        {
            FocusChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnTabClosed(object? sender, DocumentSession session)
    {
        var pane = sender as DocumentPane;
        var splitRemaining = IsSplit && pane is not null && pane.TabCount() > 0;
        var replaced = false;
        if (splitRemaining)
        {
            _closingTab = true;
        }

        try
        {
            if (pane is not null && pane.Session is null && pane.SessionAt(0) is DocumentSession next)
            {
                pane.Select(next);
                replaced = true;
            }

            if (!HasTab(session))
            {
                Finish(session);
            }

            _closingEmptySplit = true;
            bool closed;
            try
            {
                closed = CloseEmptySplit();
            }
            finally
            {
                _closingEmptySplit = false;
            }

            if (closed)
            {
                SessionChanged?.Invoke(_focus ?? _primary, EventArgs.Empty);
            }
            else
            {
                if (splitRemaining && replaced)
                {
                    SessionChanged?.Invoke(pane, EventArgs.Empty);
                }

                FocusChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _closingTab = false;
        }

        TabClosed?.Invoke(sender, session);
    }

    private bool CloseEmptySplit()
    {
        if (_second is null || _primary is null)
        {
            return false;
        }

        var primaryEmpty = _primary.TabCount() == 0;
        var secondEmpty = _second.TabCount() == 0;
        if (!primaryEmpty && !secondEmpty)
        {
            return false;
        }

        if (primaryEmpty && !secondEmpty)
        {
            var shown = _second.Session;
            for (var index = 0; index < _second.TabCount(); index++)
            {
                if (_second.SessionAt(index) is DocumentSession tab)
                {
                    _primary.AddTab(tab);
                }
            }

            if (shown is DocumentSession session)
            {
                _primary.Select(session);
            }
            else if (_primary.SessionAt(0) is DocumentSession first)
            {
                _primary.Select(first);
            }
        }

        ApplyMode(ChromeViewMode.SinglePage);
        return true;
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
        LayoutSplit(_mode == ChromeViewMode.SplitVertical);
    }

    private void CaptureSplitRatio()
    {
        if (_primary is null || _second is null)
        {
            return;
        }

        _splitRatio = DocumentSplitLayout.ReadRatio(
            _grid,
            _primary.Root,
            _second.Root,
            _mode == ChromeViewMode.SplitVertical,
            _splitRatio);
    }

    private async Task SavePaneAsync(DocumentPane pane)
    {
        try
        {
            await pane.SaveAsync();
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            _report(ex.Message);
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
