using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Common.Core;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class DocumentPaneLayout : IDisposable
{
    private readonly Grid _grid;
    private readonly UIPersistence _persistence;
    private readonly DocumentSessions _documents;
    private readonly Action<int, PageSurface> _attach;
    private readonly Action<string> _report;
    private readonly EventHandler _pageChanged;
    private readonly EventHandler _selectionChanged;
    private readonly EventHandler _drawCaptureLost;
    private readonly EventHandler _editorEscape;
    private readonly EventHandler _sessionChanged;
    private readonly EventHandler<DocumentSession> _tabClosed;
    private readonly Func<DocumentSession?> _session;
    private readonly Action _bindSession;
    private readonly Action _fillNavigation;
    private readonly Action _syncChrome;
    private readonly Action _showPropertyBar;
    private readonly Action _applyInteraction;
    private readonly Func<DocumentSession, bool> _paneHasTab;
    private readonly Action<DocumentSession> _closeSession;
    private readonly Func<double> _splitterSize;
    private readonly Func<Brush> _splitterBrush;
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
        Action<int, PageSurface> attach,
        Action<string> report,
        EventHandler pageChanged,
        EventHandler selectionChanged,
        EventHandler drawCaptureLost,
        EventHandler editorEscape,
        EventHandler sessionChanged,
        EventHandler<DocumentSession> tabClosed,
        Func<DocumentSession?> session,
        Action bindSession,
        Action fillNavigation,
        Action syncChrome,
        Action showPropertyBar,
        Action applyInteraction,
        Func<DocumentSession, bool> paneHasTab,
        Action<DocumentSession> closeSession,
        Func<double> splitterSize,
        Func<Brush> splitterBrush)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(primaryRoot);
        ArgumentNullException.ThrowIfNull(primaryPage);
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(attach);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(pageChanged);
        ArgumentNullException.ThrowIfNull(selectionChanged);
        ArgumentNullException.ThrowIfNull(drawCaptureLost);
        ArgumentNullException.ThrowIfNull(editorEscape);
        ArgumentNullException.ThrowIfNull(sessionChanged);
        ArgumentNullException.ThrowIfNull(tabClosed);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(bindSession);
        ArgumentNullException.ThrowIfNull(fillNavigation);
        ArgumentNullException.ThrowIfNull(syncChrome);
        ArgumentNullException.ThrowIfNull(showPropertyBar);
        ArgumentNullException.ThrowIfNull(applyInteraction);
        ArgumentNullException.ThrowIfNull(paneHasTab);
        ArgumentNullException.ThrowIfNull(closeSession);
        ArgumentNullException.ThrowIfNull(splitterSize);
        ArgumentNullException.ThrowIfNull(splitterBrush);
        _grid = grid;
        _persistence = persistence;
        _documents = documents;
        _splitRatio = splitRatio;
        _attach = attach;
        _report = report;
        _pageChanged = pageChanged;
        _selectionChanged = selectionChanged;
        _drawCaptureLost = drawCaptureLost;
        _editorEscape = editorEscape;
        _sessionChanged = sessionChanged;
        _tabClosed = tabClosed;
        _session = session;
        _bindSession = bindSession;
        _fillNavigation = fillNavigation;
        _syncChrome = syncChrome;
        _showPropertyBar = showPropertyBar;
        _applyInteraction = applyInteraction;
        _paneHasTab = paneHasTab;
        _closeSession = closeSession;
        _splitterSize = splitterSize;
        _splitterBrush = splitterBrush;
        _primary = new DocumentPane(primaryRoot, primaryPage, new DocumentViewPersistence(_persistence, DocumentViewPersistence.Primary));
        Wire(_primary);
        _focus = _primary;
    }

    internal DocumentPane? Primary => _primary;

    internal DocumentPane? Second => _second;

    internal DocumentPane? Focus => _focus;

    internal Task SecondSave => _secondSave;

    internal void SetSplitRatio(double ratio)
    {
        _splitRatio = ratio;
    }

    internal void Split(bool vertical)
    {
        if (_focus?.Session is not DocumentSession session || _focus is null || _primary is null)
        {
            return;
        }

        var created = _second is null;
        if (_second is null)
        {
            _second = CreatePane();
            _grid.Children.Add(_second.Root);
            foreach (var open in _documents.Items)
            {
                _second.Strip.Add(open);
            }

            _second.Show(session, _focus.Number, record: true);
            _focus = _second;
            _bindSession();
            _syncChrome();
        }

        LayoutSplit(vertical);
        _applyInteraction();
        if (created)
        {
            _second.FocusPage();
            return;
        }

        _focus?.FocusPage();
    }

    internal void CloseSplit()
    {
        if (_second is null || _primary is null)
        {
            return;
        }

        Unwire(_second);
        var held = new List<DocumentSession>();
        for (var index = 0; index < _second.Strip.Count; index++)
        {
            if (_second.Strip.SessionAt(index) is DocumentSession tab)
            {
                held.Add(tab);
            }
        }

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
        foreach (var session in held)
        {
            if (!_paneHasTab(session))
            {
                _closeSession(session);
            }
        }

        if (_focus != _primary)
        {
            _focus = _primary;
            _bindSession();
            _fillNavigation();
            _syncChrome();
            _showPropertyBar();
        }
    }

    internal double CurrentSplitRatio()
    {
        CaptureSplitRatio();
        return _splitRatio;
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
        pane.Attach = _attach;
        pane.Report = _report;
        pane.Activated += OnPaneActivated;
        pane.PageChanged += _pageChanged;
        pane.SelectionChanged += _selectionChanged;
        pane.DrawCaptureLost += _drawCaptureLost;
        pane.EditorEscape += _editorEscape;
        pane.SessionChanged += _sessionChanged;
        pane.TabClosed += _tabClosed;
    }

    private void Unwire(DocumentPane pane)
    {
        pane.Activated -= OnPaneActivated;
        pane.PageChanged -= _pageChanged;
        pane.SelectionChanged -= _selectionChanged;
        pane.DrawCaptureLost -= _drawCaptureLost;
        pane.EditorEscape -= _editorEscape;
        pane.SessionChanged -= _sessionChanged;
        pane.TabClosed -= _tabClosed;
    }

    private void OnPaneActivated(object? sender, EventArgs e)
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

        var previous = _session();
        _focus = pane;
        _bindSession();
        if (!ReferenceEquals(previous, _session()))
        {
            _fillNavigation();
        }

        _syncChrome();
        _showPropertyBar();
        pane.FocusPage();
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
            _splitterSize(),
            _splitterBrush());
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
            _report(ex.Message);
        }
    }
}
