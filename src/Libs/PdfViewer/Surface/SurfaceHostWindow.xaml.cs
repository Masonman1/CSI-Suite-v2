using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Common.Core;
using Common.UI;
using Microsoft.Win32;
using PdfViewer.Surface;

namespace PdfViewer;

public partial class SurfaceHostWindow : Window
{
    private const int FirstPage = 1;
    private const string PdfFilter = "PDF files (*.pdf)|*.pdf";
    private const string StampFilter = "Stamp files (*.png;*.pdf)|*.png;*.pdf";

    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private readonly StampLibrary _stamps;
    private readonly StaScheduler _stampSta = new();
    private readonly SplitterPositions _splitters = new();
    private readonly DocumentSessions _documents = new();
    private DocumentSession? _session;
    private SurfaceToolDefaults? _active;
    private StampSource? _stamp;
    private int _stampLoad;
    private DocumentPane? _primary;
    private DocumentPane? _second;
    private DocumentPane? _focus;
    private readonly SurfacePropertyBar _properties;
    private SurfaceToolKind _kind = SurfaceToolKind.Select;
    private Task _switching = Task.CompletedTask;
    private Task _persisting = Task.CompletedTask;
    private Task _placementSaved = Task.CompletedTask;
    private Task _secondSave = Task.CompletedTask;
    private string? _afterTools;
    private readonly ThumbnailList _thumbs = new();
    private PagesPanel? _pages;
    private int _pageNumber;
    private double _paneWidth;
    private double _splitRatio;
    private bool _splitVertical = true;
    private bool _splittersLoaded;
    private bool _refreshing;
    private bool _textMode;
    private bool _zoomMode;
    private bool _idle;
    private bool _exiting;
    private bool _keepBox;
    private bool _closed;

    internal Task PlacementSaved => _placementSaved;

    internal DocumentSession? Session => _session;

    internal PagesPanel? Pages => _pages;

    public SurfaceHostWindow(UIPersistence persistence, WindowPlacement placement, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(stamps);
        _persistence = persistence;
        _placement = placement;
        _stamps = stamps;
        InitializeComponent();
        _pages = new PagesPanel(PageList, this, () => _session, Report);
        _pages.Moved += OnPagesMoved;
        _paneWidth = ThemeSize("App.PaneWidth");
        _splitRatio = _splitters.SplitRatio;
        ApplyPaneSplitter(true);
        PaneExpander.Expanded += OnPaneExpanded;
        PaneExpander.Collapsed += OnPaneCollapsed;
        PaneSplitter.DragCompleted += OnPaneSplitterDragCompleted;
        _properties = new SurfacePropertyBar(
            TextBoxPropertyBar,
            TypewriterPropertyBar,
            ShapePropertyBar,
            RectCloudPropertyBar,
            CalloutPropertyBar,
            HighlightPropertyBar,
            StrikePropertyBar,
            new SurfacePropertyCommit(),
            new SurfacePropertyView(),
            PersistAsync,
            CurrentPage,
            () => _active);
        WindowBounds.Apply(this, placement);
        _primary = new DocumentPane(PrimaryPane, PageView, _persistence, DocumentViewStore.Primary);
        _primary.Attach = AttachShown;
        _primary.Report = Report;
        _primary.Activated += OnPaneActivated;
        _primary.PageChanged += OnPaneChanged;
        _primary.SelectionChanged += OnSelectionChanged;
        _primary.DrawCaptureLost += OnDrawCaptureLost;
        _primary.EditorEscape += OnEditorEscape;
        _primary.SessionChanged += OnPaneSessionChanged;
        _primary.TabClosed += OnTabClosed;
        _focus = _primary;
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    internal void Report(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        Fault.Text = message;
    }

    internal void ReportAfterTools(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        _afterTools = message;
    }

    internal Task LoadSampleAsync()
    {
        return OpenDocumentAsync(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            await _splitters.LoadAsync(_persistence);
            if (_splitters.HasPaneWidth)
            {
                _paneWidth = _splitters.PaneWidth;
            }

            _splitRatio = _splitters.SplitRatio;
            ApplyPaneSplitter(PaneExpander.IsExpanded);
            _splittersLoaded = true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }

        await SwitchToolAsync(SurfaceToolKind.Select);
        try
        {
            _stamps.Load();
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }

        if (_afterTools is not null)
        {
            Report(_afterTools);
        }
    }

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open",
            Filter = PdfFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await OpenDocumentAsync(dialog.FileName);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }
    }

    public async Task OpenDocumentAsync(string path)
    {
        if (_active is null && !await SwitchToolAsync(_kind))
        {
            return;
        }

        DocumentSession? session = new DocumentSession();
        session.Thumbnails.Report = Report;
        try
        {
            await session.LoadAsync(path);
            if (session.PageCount < FirstPage)
            {
                Fault.Text = "The document has no pages.";
                return;
            }

            var opened = session;
            session = null;
            _documents.Add(opened);
            AddTab(opened);
            var pane = _focus ?? _primary;
            pane?.Select(opened);
            if (pane is not null)
            {
                await pane.Ready;
                pane.History.Clear();
                pane.History.Push(pane.Read());
            }

            BindSession();
            EnableNavigation();
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
        catch (NotSupportedException ex)
        {
            ShowFault(ex);
        }
        catch (FormatException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidOperationException ex)
        {
            ShowFault(ex);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }
        finally
        {
            session?.Dispose();
        }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || string.IsNullOrWhiteSpace(session.Path))
        {
            return;
        }

        try
        {
            await session.SaveAsync();
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
        catch (NotSupportedException ex)
        {
            ShowFault(ex);
        }
        catch (FormatException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidOperationException ex)
        {
            ShowFault(ex);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            ShowFault(ex);
        }
    }

    private void OnExit(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (CurrentPage() is PageSurface page)
        {
            page.DeleteSelected();
        }
    }

    private void OnFirstPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        if (_session is DocumentSession session && session.PageCount >= FirstPage)
        {
            ShowPage(session.IdentityAt(0));
        }
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        StepPage(-1);
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        StepPage(1);
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        if (_session is DocumentSession session && session.PageCount >= FirstPage)
        {
            ShowPage(session.IdentityAt(session.PageCount - 1));
        }
    }

    private void OnPageFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        ExitToIdle();
        ApplyPageField();
        e.Handled = true;
    }

    private void OnPageField(object sender, RoutedEventArgs e)
    {
        ExitToIdle();
        ApplyPageField();
    }

    private void OnZoomIn(object sender, RoutedEventArgs e)
    {
        _focus?.ZoomIn();
    }

    private void OnZoomOut(object sender, RoutedEventArgs e)
    {
        _focus?.ZoomOut();
    }

    private void OnFitWidth(object sender, RoutedEventArgs e)
    {
        if (_focus?.Session is DocumentSession session)
        {
            _focus.FitWidth(session);
        }
    }

    private void OnUnsplit(object sender, RoutedEventArgs e)
    {
        CloseSplit();
        _focus?.FocusPage();
    }

    private void OnSplitVertical(object sender, RoutedEventArgs e)
    {
        Split(vertical: true);
    }

    private void OnSplitHorizontal(object sender, RoutedEventArgs e)
    {
        Split(vertical: false);
    }

    private void OnOneFullPage(object sender, RoutedEventArgs e)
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

    private void OnScrollingPages(object sender, RoutedEventArgs e)
    {
        if (_focus?.Session is not DocumentSession)
        {
            return;
        }

        _focus.ToggleMode();
        _focus.FocusPage();
    }

    private void OnSelectText(object sender, RoutedEventArgs e)
    {
        _textMode = true;
        _zoomMode = false;
        ApplyInteraction();
    }

    private void OnZoomTool(object sender, RoutedEventArgs e)
    {
        _zoomMode = true;
        _textMode = false;
        ApplyInteraction();
    }

    private void OnPreviousView(object sender, RoutedEventArgs e)
    {
        if (_focus is not DocumentPane pane || pane.Session is not DocumentSession session || !pane.History.TryPrevious(out var state))
        {
            return;
        }

        ExitToIdle();
        pane.Restore(session, state);
        pane.FocusPage();
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
        if (_focus is not DocumentPane pane || pane.Session is not DocumentSession session || !pane.History.TryNext(out var state))
        {
            return;
        }

        ExitToIdle();
        pane.Restore(session, state);
        pane.FocusPage();
    }

    private void OnTogglePane(object sender, RoutedEventArgs e)
    {
        PaneExpander.IsExpanded = !PaneExpander.IsExpanded;
    }

    private void OnPaneExpanded(object sender, RoutedEventArgs e)
    {
        ApplyPaneSplitter(true);
    }

    private void OnPaneCollapsed(object sender, RoutedEventArgs e)
    {
        _paneWidth = PaneSplitterLayout.ReadWidth(PaneColumn, _paneWidth);
        ApplyPaneSplitter(false);
    }

    private void OnPageSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing || _pages?.Dragging == true || PageList.SelectedItem is not PageThumbnail thumb)
        {
            return;
        }

        ExitToIdle();
        ShowPage(thumb.Identity);
    }

    private void OnPagesMoved(object? sender, EventArgs e)
    {
        EnsureThumbs();
        ApplyPageOrder();
        if (_focus?.Session is DocumentSession ordered && _focus.View.Mode == DocumentViewMode.Continuous)
        {
            _focus.SetMode(ordered, DocumentViewMode.Continuous);
        }
        _refreshing = true;
        FillBookmarks();
        _refreshing = false;
        SyncChrome();
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_refreshing || e.NewValue is not TreeViewItem item || item.Tag is not int page)
        {
            return;
        }

        if (_session is not DocumentSession session || page < FirstPage || page > session.PageCount)
        {
            return;
        }

        ExitToIdle();
        ShowPage(session.IdentityAt(page - FirstPage));
    }

    private void ShowPage(int page)
    {
        if (_session is not DocumentSession session || page < FirstPage || page > session.PageCount)
        {
            return;
        }

        if (page == _pageNumber && _focus?.View.Mode != DocumentViewMode.Continuous)
        {
            return;
        }

        if (_pageNumber >= FirstPage)
        {
            ExitToIdle();
        }

        if (_focus is not DocumentPane pane)
        {
            return;
        }

        pane.Show(session, page, record: true);
        ShowPropertyBar();
        EnableNavigation();
        pane.FocusPage();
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

        var previous = _session;
        _focus = pane;
        BindSession();
        if (!ReferenceEquals(previous, _session))
        {
            FillNavigation();
        }

        SyncChrome();
        ShowPropertyBar();
        pane.FocusPage();
    }

    private void OnPaneChanged(object? sender, EventArgs e)
    {
        if (sender == _focus)
        {
            SyncChrome();
        }
    }

    private void OnPaneSessionChanged(object? sender, EventArgs e)
    {
        if (sender != _focus)
        {
            return;
        }

        BindSession();
        FillNavigation();
        SyncChrome();
        ShowPropertyBar();
        if (_session is null)
        {
            ClearDocumentChrome();
        }
        else
        {
            EnableNavigation();
        }
    }

    private void OnTabClosed(object? sender, DocumentSession session)
    {
        if (sender is not DocumentPane pane)
        {
            return;
        }

        pane.DropTab(session);
        if (!PaneHasTab(session))
        {
            CloseSession(session);
        }

        BindSession();
        if (_session is null)
        {
            FillNavigation();
            ClearDocumentChrome();
            ShowPropertyBar();
            return;
        }

        FillNavigation();
        SyncChrome();
        EnableNavigation();
        ShowPropertyBar();
    }

    private void SyncChrome()
    {
        if (_session is not DocumentSession session || _focus is not DocumentPane pane || pane.Number < FirstPage)
        {
            return;
        }

        var page = pane.Number;
        _pageNumber = page;
        _refreshing = true;
        var selected = session.IndexOf(page);
        PageField.Text = (selected + FirstPage).ToString(CultureInfo.InvariantCulture);
        PageLabel.Text = string.Create(CultureInfo.InvariantCulture, $"/ {session.PageCount}");
        if (selected >= 0 && selected < PageList.Items.Count)
        {
            PageList.SelectedIndex = selected;
        }

        var hasPrevious = selected > 0;
        var hasNext = selected >= 0 && selected < session.PageCount - 1;
        FirstPageButton.IsEnabled = hasPrevious;
        PreviousPageButton.IsEnabled = hasPrevious;
        NextPageButton.IsEnabled = hasNext;
        LastPageButton.IsEnabled = hasNext;
        PageField.IsEnabled = true;
        SaveButton.IsEnabled = true;
        _refreshing = false;
    }

    private void EnableNavigation()
    {
        SelectTextButton.IsEnabled = true;
        ZoomToolButton.IsEnabled = true;
        OneFullPageButton.IsEnabled = true;
        ScrollingPagesButton.IsEnabled = true;
        SplitVerticalButton.IsEnabled = true;
        SplitHorizontalButton.IsEnabled = true;
        UnsplitButton.IsEnabled = true;
        PreviousViewButton.IsEnabled = true;
        NextViewButton.IsEnabled = true;
    }

    private void Split(bool vertical)
    {
        if (_focus?.Session is not DocumentSession session || _focus is null || _primary is null)
        {
            return;
        }

        var created = _second is null;
        if (_second is null)
        {
            _second = CreatePane();
            DocumentGrid.Children.Add(_second.Root);
            foreach (var open in _documents.Items)
            {
                _second.AddTab(open);
            }

            _second.Show(session, _focus.Number, record: true);
            _focus = _second;
            BindSession();
            SyncChrome();
        }

        LayoutSplit(vertical);
        ApplyInteraction();
        if (created)
        {
            _second.FocusPage();
            return;
        }

        _focus?.FocusPage();
    }

    private DocumentPane CreatePane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        var pane = new DocumentPane(root, page, _persistence, DocumentViewStore.Second);
        pane.Attach = AttachShown;
        pane.Report = Report;
        pane.Activated += OnPaneActivated;
        pane.PageChanged += OnPaneChanged;
        pane.SelectionChanged += OnSelectionChanged;
        pane.DrawCaptureLost += OnDrawCaptureLost;
        pane.EditorEscape += OnEditorEscape;
        pane.SessionChanged += OnPaneSessionChanged;
        pane.TabClosed += OnTabClosed;
        return pane;
    }

    private void LayoutSplit(bool vertical)
    {
        if (_primary is null || _second is null)
        {
            return;
        }

        if (DocumentSplitLayout.Find(DocumentGrid) is not null)
        {
            CaptureSplitRatio();
        }

        _splitVertical = vertical;
        DocumentSplitLayout.Show(
            DocumentGrid,
            _primary.Root,
            _second.Root,
            vertical,
            _splitRatio,
            ThemeSize("App.SplitterWidth"),
            (Brush)FindResource("App.Border"));
        if (DocumentSplitLayout.Find(DocumentGrid) is GridSplitter splitter)
        {
            splitter.DragCompleted -= OnSplitSplitterDragCompleted;
            splitter.DragCompleted += OnSplitSplitterDragCompleted;
        }
    }

    private void CloseSplit()
    {
        if (_second is null || _primary is null)
        {
            return;
        }

        _second.Activated -= OnPaneActivated;
        _second.PageChanged -= OnPaneChanged;
        _second.SelectionChanged -= OnSelectionChanged;
        _second.DrawCaptureLost -= OnDrawCaptureLost;
        _second.EditorEscape -= OnEditorEscape;
        _second.SessionChanged -= OnPaneSessionChanged;
        _second.TabClosed -= OnTabClosed;
        var held = new List<DocumentSession>();
        for (var index = 0; index < _second.TabCount; index++)
        {
            if (_second.SessionAt(index) is DocumentSession tab)
            {
                held.Add(tab);
            }
        }
        CaptureSplitRatio();
        if (DocumentSplitLayout.Find(DocumentGrid) is GridSplitter splitter)
        {
            splitter.DragCompleted -= OnSplitSplitterDragCompleted;
        }

        _secondSave = SavePaneAsync(_second);
        _second.Reset();
        DocumentGrid.Children.Remove(_second.Root);
        DocumentSplitLayout.Hide(DocumentGrid, _primary.Root);
        _second = null;
        foreach (var session in held)
        {
            if (!PaneHasTab(session))
            {
                CloseSession(session);
            }
        }

        if (_focus != _primary)
        {
            _focus = _primary;
            BindSession();
            FillNavigation();
            SyncChrome();
            ShowPropertyBar();
        }
    }

    private async void OnSelect(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Select);
    }

    private async void OnHand(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Hand);
    }

    private async void OnRectangle(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Rectangle);
    }

    private async void OnLine(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Line);
    }

    private async void OnArrow(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Arrow);
    }

    private async void OnCloud(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Cloud);
    }

    private async void OnTextBox(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.TextBox);
    }

    private async void OnTypewriter(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Typewriter);
    }

    private async void OnCallout(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Callout);
    }

    private void OnStamp(object sender, RoutedEventArgs e)
    {
        try
        {
            StampPicker.Open(StampButton, _stamps.Load(), OnChooseStamp, OnImportStamp);
            Fault.Text = string.Empty;
        }
        catch (IOException ex)
        {
            ShowFault(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowFault(ex);
        }
        catch (InvalidDataException ex)
        {
            ShowFault(ex);
        }
    }

    private async void OnHighlight(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.Highlight);
    }

    private async void OnStrikeThrough(object sender, RoutedEventArgs e)
    {
        await SwitchToolAsync(SurfaceToolKind.StrikeThrough);
    }

    private async void OnChooseStamp(StampEntry entry)
    {
        var kind = _kind;
        var session = _session;
        var switching = _switching;
        var load = _stampLoad;
        try
        {
            if (_closed)
            {
                return;
            }

            load = ++_stampLoad;
            var loaded = await _stampSta.Run(() => StampSource.From(entry), CancellationToken.None);
            await ApplyLoadedStampAsync(loaded, kind, session, switching, load);
        }
        catch (ObjectDisposedException)
        {
            if (_closed)
            {
                return;
            }

            throw;
        }
        catch (IOException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (InvalidDataException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (NotSupportedException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (FormatException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (InvalidOperationException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
    }

    private async void OnImportStamp()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import stamp",
            Filter = StampFilter,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var kind = _kind;
        var session = _session;
        var switching = _switching;
        var load = _stampLoad;
        try
        {
            var importing = ImportStampFileAsync(dialog.FileName);
            load = _stampLoad;
            await importing;
        }
        catch (ObjectDisposedException)
        {
            if (_closed)
            {
                return;
            }

            throw;
        }
        catch (IOException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (InvalidDataException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (NotSupportedException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (FormatException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
        catch (InvalidOperationException ex)
        {
            ShowStampFault(ex, kind, session, switching, load);
        }
    }

    internal async Task ImportStampFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var kind = _kind;
        var session = _session;
        var switching = _switching;
        if (_closed)
        {
            return;
        }

        var load = ++_stampLoad;
        var loaded = await _stampSta.Run(
            () =>
            {
                var bytes = File.ReadAllBytes(path);
                var name = Path.GetFileNameWithoutExtension(path);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = "Stamp";
                }

                return StampSource.Import(_stamps, name, bytes);
            },
            CancellationToken.None);
        await ApplyLoadedStampAsync(loaded, kind, session, switching, load);
    }

    private async Task ApplyLoadedStampAsync(
        StampSource loaded,
        SurfaceToolKind kind,
        DocumentSession? session,
        Task switching,
        int load)
    {
        if (StampLoadAbandoned(kind, session, switching, load))
        {
            return;
        }

        _stamp = loaded;
        await SwitchToolAsync(SurfaceToolKind.Stamp);
        if (_closed)
        {
            return;
        }

        Fault.Text = string.Empty;
    }

    private bool StampLoadAbandoned(SurfaceToolKind kind, DocumentSession? session, Task switching, int load)
    {
        return _closed
            || load != _stampLoad
            || _kind != kind
            || !ReferenceEquals(_session, session)
            || !ReferenceEquals(_switching, switching);
    }

    private void ShowStampFault(
        Exception exception,
        SurfaceToolKind kind,
        DocumentSession? session,
        Task switching,
        int load)
    {
        if (StampLoadAbandoned(kind, session, switching, load))
        {
            return;
        }

        ShowFault(exception);
    }


    private Task<bool> SwitchToolAsync(SurfaceToolKind kind)
    {
        var run = SwitchAfterAsync(_switching, _persisting, kind);
        _switching = run;
        return run;
    }

    private async Task<bool> SwitchAfterAsync(Task previous, Task persisting, SurfaceToolKind kind)
    {
        await previous;
        await persisting;
        try
        {
            ExitToIdle();
            _active = await SurfaceToolDefaults.OpenAsync(_persistence, kind);
            _kind = kind;
            _idle = false;
            _textMode = false;
            _zoomMode = false;
            ApplyInteraction();
            AttachTool();
            ShowPropertyBar();
            Fault.Text = string.Empty;
            return true;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            return false;
        }
    }


    private Task PersistAsync(Func<Task> work)
    {
        var run = PersistAfterAsync(_persisting, _switching, work);
        _persisting = run;
        return run;
    }

    private async Task PersistAfterAsync(Task previous, Task switching, Func<Task> work)
    {
        await previous;
        await switching;
        try
        {
            await work();
            ShowPropertyBar();
            Fault.Text = string.Empty;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
            ShowPropertyBar();
        }
    }


    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (KeepsCommittedStroke() || KeepsCommittedBox() || KeepsCommittedStamp() || KeepsCommittedBand())
        {
            ExitToIdle();
        }
        else if (_idle && SelectedMarkup() is null)
        {
            ExitToIdle();
        }

        ShowPropertyBar();
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        ExitToIdle();
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        _keepBox = true;
        try
        {
            ExitToIdle();
        }
        finally
        {
            _keepBox = false;
        }
    }

    private void ExitToIdle()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        try
        {
            var keepSelection = KeepsCommittedMarkup();
            CommitOpenEditor();
            CancelActiveTool();
            StopActiveTool();
            if (!keepSelection)
            {
                ClearSelection();
            }

            _idle = true;
            _active = null;
            ApplyInteraction();
            ShowPropertyBar();
        }
        finally
        {
            _exiting = false;
        }
    }

    private bool CancelPendingStroke()
    {
        if (!StrokeToolActive())
        {
            return false;
        }

        return CurrentPage() is PageSurface page && page.Cancel();
    }

    private bool StrokeToolActive()
    {
        return !_idle && (_kind == SurfaceToolKind.Line
            || _kind == SurfaceToolKind.Arrow
            || _kind == SurfaceToolKind.Rectangle
            || _kind == SurfaceToolKind.Cloud);
    }

    private bool KeepsCommittedStroke()
    {
        if (_idle)
        {
            return false;
        }

        if (_kind == SurfaceToolKind.Line)
        {
            return SelectedMarkup() is LineMarkup;
        }

        if (_kind == SurfaceToolKind.Arrow)
        {
            return SelectedMarkup() is ArrowMarkup;
        }

        if (_kind == SurfaceToolKind.Cloud)
        {
            return SelectedMarkup() is CloudMarkup;
        }

        return _kind == SurfaceToolKind.Rectangle && SelectedMarkup() is RectangleMarkup;
    }

    private bool KeepsCommittedMarkup()
    {
        if (KeepsCommittedStroke())
        {
            return true;
        }

        if (!_idle
            && _kind == SurfaceToolKind.Typewriter
            && SelectedMarkup() is TypewriterMarkup markup
            && CurrentPage() is PageSurface page
            && page.Layer.Items.Contains(markup))
        {
            return true;
        }

        if (KeepsCommittedBox())
        {
            return true;
        }

        if (KeepsCommittedStamp())
        {
            return true;
        }

        return _keepBox
            && SelectedMarkup() is IMarkup kept
            && IsBoxedMarkup(kept)
            && CurrentPage() is PageSurface textPage
            && textPage.Layer.Items.Contains(kept);
    }

    private bool KeepsCommittedBox()
    {
        if (_idle || CurrentPage() is not PageSurface page || SelectedMarkup() is not IMarkup markup)
        {
            return false;
        }

        if (!page.Layer.Items.Contains(markup))
        {
            return false;
        }

        return (_kind == SurfaceToolKind.TextBox && markup is TextBoxMarkup)
            || (_kind == SurfaceToolKind.Callout && markup is PdfViewer.Surface.CalloutMarkup);
    }

    private bool KeepsCommittedStamp()
    {
        if (_idle || _kind != SurfaceToolKind.Stamp || CurrentPage() is not PageSurface page)
        {
            return false;
        }

        return SelectedMarkup() is Surface.StampMarkup markup && page.Layer.Items.Contains(markup);
    }

    private bool KeepsCommittedBand()
    {
        if (_idle)
        {
            return false;
        }

        if (_kind == SurfaceToolKind.Highlight)
        {
            return SelectedMarkup() is HighlightMarkup;
        }

        return _kind == SurfaceToolKind.StrikeThrough && SelectedMarkup() is StrikeThroughMarkup;
    }

    private static bool IsBoxedMarkup(IMarkup? markup)
    {
        return markup is TextBoxMarkup or PdfViewer.Surface.CalloutMarkup;
    }

    private void CommitOpenEditor()
    {
        _primary?.CommitOpenEditor();
        _second?.CommitOpenEditor();
    }

    private void CancelActiveTool()
    {
        EachShown(page => page.Cancel());
    }

    private void StopActiveTool()
    {
        EachShown(page => page.Stop());
    }

    private void ClearSelection()
    {
        EachShown(page => page.ClearSelection());
    }

    private void EachShown(Action<PageSurface> action)
    {
        if (_primary is DocumentPane primary && primary.Session is DocumentSession primarySession && primary.Number >= FirstPage)
        {
            action(primarySession.Page(primary.Number));
        }

        if (_second is DocumentPane second && second.Session is DocumentSession secondSession && second.Number >= FirstPage)
        {
            action(secondSession.Page(second.Number));
        }
    }

    private void AttachTool()
    {
        _primary?.AttachShown();
        _second?.AttachShown();
    }

    private void AttachShown(int page, PageSurface surface)
    {
        if (_idle || _active is not SurfaceToolDefaults defaults || SessionOf(surface) is not DocumentSession session)
        {
            surface.Stop();
            return;
        }

        if (UsesBands(defaults.Kind))
        {
            DiscardedTaskFault.Observe(AttachBandAsync(session, page, surface, defaults), Dispatcher, Report);
            return;
        }

        surface.Attach(CreateTool(surface, defaults, []));
    }

    private async Task AttachBandAsync(DocumentSession session, int page, PageSurface surface, SurfaceToolDefaults defaults)
    {
        var fragments = await session.FragmentsAsync(page);
        await Dispatcher.InvokeAsync(() =>
        {
            if (_active is not SurfaceToolDefaults active || active.Kind != defaults.Kind)
            {
                return;
            }

            surface.Attach(CreateTool(surface, defaults, fragments));
            ShowBandFragments(session, page, fragments);
        }).Task.ConfigureAwait(true);
    }

    private void ShowBandFragments(DocumentSession session, int page, IReadOnlyList<PageFragment> fragments)
    {
        if (_primary is DocumentPane primary && ReferenceEquals(primary.Session, session) && primary.Number == page)
        {
            primary.Page.SetFragments(fragments);
        }

        if (_second is DocumentPane second && ReferenceEquals(second.Session, session) && second.Number == page)
        {
            second.Page.SetFragments(fragments);
        }
    }

    private DocumentSession? SessionOf(PageSurface surface)
    {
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

    private ISurfaceTool CreateTool(PageSurface surface, SurfaceToolDefaults defaults, IReadOnlyList<PageFragment> fragments)
    {
        var layer = surface.Layer;
        var overlay = surface.Overlay;
        if (defaults.Kind is SurfaceToolKind.Select or SurfaceToolKind.Hand)
        {
            return new SurfacePointerTool();
        }

        if (defaults.Kind == SurfaceToolKind.Stamp)
        {
            return new StampTool(layer, overlay, _stamp);
        }

        if (defaults.Kind == SurfaceToolKind.Line)
        {
            return new LineTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Arrow)
        {
            return new ArrowTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Cloud)
        {
            return new CloudTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            return new TextBoxTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Typewriter)
        {
            return new TypewriterTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Callout)
        {
            return new CalloutTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Highlight)
        {
            return new HighlightTool(layer, overlay, defaults, fragments);
        }

        if (defaults.Kind == SurfaceToolKind.StrikeThrough)
        {
            return new StrikeThroughTool(layer, overlay, defaults, fragments);
        }

        return new RectangleTool(layer, overlay, defaults);
    }

    private static bool UsesBands(SurfaceToolKind kind)
    {
        return kind is SurfaceToolKind.Highlight or SurfaceToolKind.StrikeThrough;
    }

    private void ShowPropertyBar()
    {
        TextBoxPropertyBar.Visibility = Visibility.Collapsed;
        TypewriterPropertyBar.Visibility = Visibility.Collapsed;
        ShapePropertyBar.Visibility = Visibility.Collapsed;
        RectCloudPropertyBar.Visibility = Visibility.Collapsed;
        CalloutPropertyBar.Visibility = Visibility.Collapsed;
        HighlightPropertyBar.Visibility = Visibility.Collapsed;
        StrikePropertyBar.Visibility = Visibility.Collapsed;
        if (_properties.Show() is UserControl bar)
        {
            bar.Visibility = Visibility.Visible;
        }
    }

    private PageSurface? CurrentPage()
    {
        if (_focus?.Session is DocumentSession session && _focus.Number >= FirstPage && _focus.Number <= session.PageCount)
        {
            return session.Page(_focus.Number);
        }

        return null;
    }

    private IMarkup? SelectedMarkup()
    {
        return CurrentPage()?.Selected;
    }

    private void ApplyInteraction()
    {
        var hand = !_idle && !_textMode && !_zoomMode && _kind == SurfaceToolKind.Hand;
        var select = !_idle && !_textMode && !_zoomMode && _kind == SurfaceToolKind.Select;
        _primary?.ApplyTools(hand, select, _textMode, _zoomMode);
        _second?.ApplyTools(hand, select, _textMode, _zoomMode);
        Mark(HighlightButton, SurfaceToolKind.Highlight);
        Mark(StrikeThroughButton, SurfaceToolKind.StrikeThrough);
        Mark(TextButton, SurfaceToolKind.TextBox);
        Mark(TypewriterButton, SurfaceToolKind.Typewriter);
        Mark(CalloutButton, SurfaceToolKind.Callout);
        Mark(RectangleButton, SurfaceToolKind.Rectangle);
        Mark(LineButton, SurfaceToolKind.Line);
        Mark(ArrowButton, SurfaceToolKind.Arrow);
        Mark(CloudButton, SurfaceToolKind.Cloud);
        Mark(StampButton, SurfaceToolKind.Stamp);
        MarkActive(PanButton, hand);
        MarkActive(NavSelectButton, select);
        MarkActive(SelectTextButton, _textMode);
        MarkActive(ZoomToolButton, _zoomMode);
    }

    private void Mark(Button button, SurfaceToolKind kind)
    {
        button.Background = (Brush)FindResource(!_idle && _kind == kind ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void ApplyPageField()
    {
        if (_refreshing || _session is not DocumentSession session || _pageNumber < FirstPage)
        {
            return;
        }

        var text = PageNumberText(PageField.Text);
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page)
            || page < FirstPage
            || page > session.PageCount)
        {
            PageField.Text = (session.IndexOf(_pageNumber) + FirstPage).ToString(CultureInfo.InvariantCulture);
            return;
        }

        var identity = session.IdentityAt(page - FirstPage);
        if (identity == _pageNumber)
        {
            return;
        }

        ShowPage(identity);
    }

    private static string PageNumberText(string text)
    {
        var trimmed = text.Trim();
        var slash = trimmed.IndexOf('/');
        return slash < 0 ? trimmed : trimmed[..slash].Trim();
    }

    private void StepPage(int delta)
    {
        if (_session is DocumentSession session && session.TryStep(_pageNumber, delta, out var next))
        {
            ShowPage(next);
        }
    }

    private void EnsureThumbs()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _thumbs.Ensure(session);
    }

    private void ApplyPageOrder()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _refreshing = true;
        PageList.ItemsSource = _thumbs.Ordered(session);
        _refreshing = false;
    }

    private void FillNavigation()
    {
        _refreshing = true;
        DetachThumbnails();
        PageList.ItemsSource = null;
        BookmarkTree.Items.Clear();
        _thumbs.Clear();
        if (_session is DocumentSession session)
        {
            _thumbs.Reset(session);
            session.Thumbnails.Ready += OnThumbnailReady;
            PageList.ItemsSource = _thumbs.Ordered(session);
            FillBookmarks();
        }

        _refreshing = false;
    }

    private void FillBookmarks()
    {
        BookmarkTree.Items.Clear();
        if (_session is not DocumentSession session)
        {
            return;
        }

        foreach (var bookmark in session.Bookmarks)
        {
            BookmarkTree.Items.Add(CreateBookmark(bookmark));
        }
    }

    private void DetachThumbnails()
    {
        if (_session is DocumentSession session)
        {
            session.Thumbnails.Ready -= OnThumbnailReady;
        }
    }

    private void OnThumbnailReady(object? sender, ThumbnailReadyEventArgs e)
    {
        if (_session is not DocumentSession session || !ReferenceEquals(sender, session.Thumbnails))
        {
            return;
        }

        _thumbs.Apply(e.Page, e.Image);
    }

    private TreeViewItem CreateBookmark(PdfBookmark bookmark)
    {
        var item = new TreeViewItem
        {
            Header = bookmark.Title,
            Tag = bookmark.Page,
            IsExpanded = true
        };
        foreach (var child in bookmark.Children)
        {
            item.Items.Add(CreateBookmark(child));
        }

        return item;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox)
        {
            return;
        }

        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            var text = _focus?.SelectedText() ?? string.Empty;
            if (text.Length == 0)
            {
                return;
            }

            try
            {
                Clipboard.SetText(text);
                e.Handled = true;
            }
            catch (ExternalException ex)
            {
                Fault.Text = ex.Message;
            }

            return;
        }

        if (e.Key == Key.Space)
        {
            if (_focus?.IsEditing == true)
            {
                return;
            }

            _primary?.SetSpace(true);
            _second?.SetSpace(true);
            e.Handled = true;
            return;
        }

        if (_focus?.IsEditing == true)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            if (CurrentPage() is PageSurface page && page.Finish())
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.Escape)
        {
            if (_pages?.Dragging == true)
            {
                _pages.Cancel();
                e.Handled = true;
                return;
            }

            if (!CancelPendingStroke())
            {
                ExitToIdle();
            }

            e.Handled = true;
            return;
        }

        if (e.Key == Key.Delete)
        {
            if (CurrentPage() is PageSurface page && page.DeleteSelected())
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key is Key.PageDown or Key.Right)
        {
            ExitToIdle();
            StepPage(1);
            e.Handled = true;
            return;
        }

        if (e.Key is Key.PageUp or Key.Left)
        {
            ExitToIdle();
            StepPage(-1);
            e.Handled = true;
        }
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space)
        {
            return;
        }

        _primary?.SetSpace(false);
        _second?.SetSpace(false);
        e.Handled = true;
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        _closed = true;
        if (_primary is not null)
        {
            _primary.Activated -= OnPaneActivated;
            _primary.PageChanged -= OnPaneChanged;
            _primary.SelectionChanged -= OnSelectionChanged;
            _primary.DrawCaptureLost -= OnDrawCaptureLost;
            _primary.EditorEscape -= OnEditorEscape;
            _primary.SessionChanged -= OnPaneSessionChanged;
            _primary.TabClosed -= OnTabClosed;
        }

        var bounds = WindowBounds.Read(this);
        var paneWidth = CurrentPaneWidth();
        var splitRatio = CurrentSplitRatio();
        _placementSaved = CloseWindowAsync(bounds, paneWidth, splitRatio);
        await _placementSaved;
    }

    private async Task CloseWindowAsync(
        (double Left, double Top, double Width, double Height, string State) bounds,
        double paneWidth,
        double splitRatio)
    {
        try
        {
            await _secondSave;
            await SavePaneViewsAsync();
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }

        CloseSplit();
        PaneExpander.Expanded -= OnPaneExpanded;
        PaneExpander.Collapsed -= OnPaneCollapsed;
        PaneSplitter.DragCompleted -= OnPaneSplitterDragCompleted;
        if (_pages is not null)
        {
            _pages.Moved -= OnPagesMoved;
            _pages.Cancel();
        }

        DetachThumbnails();
        _thumbs.Clear();
        _documents.Dispose();
        _stampSta.Dispose();
        _session = null;
        await SaveCloseAsync(bounds, paneWidth, splitRatio);
    }

    private async Task SaveCloseAsync(
        (double Left, double Top, double Width, double Height, string State) bounds,
        double paneWidth,
        double splitRatio)
    {
        if (_splittersLoaded)
        {
            await SplitterPositionsSave.SaveAsync(_persistence, _splitters, paneWidth, splitRatio, Report);
        }

        await WindowPlacementSave.SaveAsync(_persistence, _placement, bounds, Report);
    }

    private async Task SavePaneViewsAsync()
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

    private async Task SavePaneAsync(DocumentPane pane)
    {
        try
        {
            await pane.SaveAsync();
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Fault.Text = ex.Message;
        }
    }

    private void ApplyPaneSplitter(bool open)
    {
        var minWidth = open ? ThemeSize("App.ThumbWidth") : 0;
        PaneSplitterLayout.Apply(PaneColumn, PaneSplitter, _paneWidth, minWidth, open);
    }

    private void OnPaneSplitterDragCompleted(object sender, DragCompletedEventArgs e)
    {
        _paneWidth = PaneSplitterLayout.ReadWidth(PaneColumn, _paneWidth);
        ApplyPaneSplitter(PaneExpander.IsExpanded);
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

        _splitRatio = DocumentSplitLayout.ReadRatio(DocumentGrid, _primary.Root, _second.Root, _splitVertical, _splitRatio);
    }

    private double CurrentPaneWidth()
    {
        if (PaneExpander.IsExpanded)
        {
            return PaneSplitterLayout.ReadWidth(PaneColumn, _paneWidth);
        }

        return _paneWidth;
    }

    private double CurrentSplitRatio()
    {
        CaptureSplitRatio();
        return _splitRatio;
    }

    private double ThemeSize(string key)
    {
        return (double)FindResource(key);
    }

    private void ShowFault(Exception exception)
    {
        Fault.Text = exception.Message;
    }

    private void BindSession()
    {
        _session = _focus?.Session;
    }

    private void AddTab(DocumentSession session)
    {
        _primary?.AddTab(session);
        _second?.AddTab(session);
    }

    private bool PaneHasTab(DocumentSession session)
    {
        if (_primary?.HasTab(session) == true)
        {
            return true;
        }

        return _second?.HasTab(session) == true;
    }

    private void CloseSession(DocumentSession session)
    {
        _primary?.Forget(session);
        _second?.Forget(session);
        _documents.Remove(session);
        session.Dispose();
    }

    private void ClearDocumentChrome()
    {
        _pageNumber = 0;
        PageField.Text = string.Empty;
        PageLabel.Text = string.Empty;
        PageField.IsEnabled = false;
        SaveButton.IsEnabled = false;
        FirstPageButton.IsEnabled = false;
        PreviousPageButton.IsEnabled = false;
        NextPageButton.IsEnabled = false;
        LastPageButton.IsEnabled = false;
        SelectTextButton.IsEnabled = false;
        ZoomToolButton.IsEnabled = false;
        OneFullPageButton.IsEnabled = false;
        ScrollingPagesButton.IsEnabled = false;
        SplitVerticalButton.IsEnabled = false;
        SplitHorizontalButton.IsEnabled = false;
        UnsplitButton.IsEnabled = false;
        PreviousViewButton.IsEnabled = false;
        NextViewButton.IsEnabled = false;
    }
}
