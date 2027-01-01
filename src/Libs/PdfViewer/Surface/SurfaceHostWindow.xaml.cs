using System.ComponentModel;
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
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.Surface;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern host window owner.")]
[SuppressMessage("NDepend", "ND1301:TypesWithDisposableInstanceFieldsMustBeDisposable", Justification = "Host window owns disposable chrome whose lifetime matches the window.")]
public partial class SurfaceHostWindow : Window
{
    private const int FirstPage = 1;
    private const string StampFilter = "Stamp files (*.png;*.pdf)|*.png;*.pdf";
    private const string SetToCurrentPageHeader = "Set to Current Page";
    private const string MovePageHeader = "Move page…";

    private readonly UIPersistence _persistence;
    private readonly WindowPlacement _placement;
    private readonly StampLibrary _stamps;
    private readonly StaScheduler _stampSta = new();
    private readonly StampLoadSequence _stampLoads = new();
    private readonly SplitterPositions _splitters = new();
    private readonly DocumentSessions _documents = new();
    private readonly DocumentOpenSave _openSave;
    private readonly ChromeNavigationSync _chrome;
    private readonly ChromeState _state;
    private readonly ToolSwitch _tools;
    private readonly DocumentPaneLayout _layout = null!;
    private readonly ToolAttacher _attacher = null!;
    private readonly SurfacePropertyBar _properties = null!;
    private readonly ToolStripHighlight _highlight = null!;
    private readonly ModeButtonHighlight _modes = null!;
    private readonly List<DocumentPane> _panes = [];
    private DocumentSession? _session;
    private StampSource? _stamp;
    private Task _persisting = Task.CompletedTask;
    private Task _placementSaved = Task.CompletedTask;
    private string? _afterTools;
    private readonly NavigationList _navigation = new();
    private PagesPanel? _pages;
    private double _paneWidth;
    private bool _splittersLoaded;
    private bool _closed;
    private bool _closeReady;
    private TreeViewItem? _renaming;
    private string? _renameTitle;

    internal Task PlacementSaved => _placementSaved;

    internal DocumentSession? Session => _session;

    internal PagesPanel? Pages => _pages;

    internal ListBox CurrentPageList => _navigation.CurrentList;

    internal TreeView CurrentBookmarkTree => _navigation.CurrentTree;

    internal static readonly DependencyProperty ShowBookmarkPagesProperty = DependencyProperty.Register(
        nameof(ShowBookmarkPages),
        typeof(bool),
        typeof(SurfaceHostWindow),
        new PropertyMetadata(false));

    public bool ShowBookmarkPages
    {
        get => (bool)GetValue(ShowBookmarkPagesProperty);
        set => SetValue(ShowBookmarkPagesProperty, value);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (NavigationSessionTests).")]
    internal bool HasNavigation(DocumentSession session) => _navigation.Has(session);

    public SurfaceHostWindow(UIPersistence persistence, WindowPlacement placement, StampLibrary stamps)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(stamps);
        _persistence = persistence;
        _placement = placement;
        _stamps = stamps;
        InitializeComponent();
        _navigation.Attach(PageHost, BookmarkHost, CreateBookmark);
        _pages = new PagesPanel(PageHost, () => _navigation.CurrentList, this, () => _session, Report);
        _pages.Moved += OnPagesMoved;
        _pages.GoToPage += OnThumbnailGoToPage;
        _paneWidth = ThemeSize("App.PaneWidth");
        ApplyPaneSplitter(true);
        PaneExpander.Expanded += OnPaneExpanded;
        PaneExpander.Collapsed += OnPaneCollapsed;
        PaneSplitter.DragCompleted += OnPaneSplitterDragCompleted;
        WindowBounds.ApplyBounds(this, placement);
        _layout = new DocumentPaneLayout(
            DocumentGrid,
            PrimaryPane,
            PageView,
            _documents,
            _splitters.SplitRatio,
            ThemeSize("App.SplitterWidth"),
            (Brush)FindResource("App.Border"));
        _tools = new ToolSwitch(_persistence, Report, _layout);
        _layout.SessionChanged += OnPaneSessionChanged;
        _layout.TabClosed += OnTabClosed;
        _layout.SplitChanged += OnLayoutSplitChanged;
        _layout.PaneOpened += WatchPane;
        _layout.PaneClosed += UnwatchPane;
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
            () => _layout.CurrentPage(),
            () => _tools.Active,
            Report,
            _tools,
            _layout);
        _state = new ChromeState(
            SinglePageButton,
            ScrollingPagesButton,
            FitWidth,
            ExtractPagesItem,
            SplitDocumentItem,
            SplitVerticalButton,
            SplitHorizontalButton,
            OneFullPageButton,
            SelectTextButton,
            ZoomToolButton,
            FirstPageButton,
            PreviousPageButton,
            NextPageButton,
            LastPageButton,
            PreviousViewButton,
            NextViewButton,
            RenderModeButton,
            BookmarkNewButton,
            BookmarkRenameButton,
            BookmarkDeleteButton,
            BookmarkMoveUpButton,
            BookmarkMoveDownButton,
            BookmarkIndentButton,
            BookmarkOutdentButton,
            BookmarkSetDestinationButton,
            () => _navigation.CurrentTree,
            _layout);
        _highlight = new ToolStripHighlight(
            this,
            _tools,
            HighlightButton,
            StrikeThroughButton,
            TextButton,
            TypewriterButton,
            CalloutButton,
            RectangleButton,
            LineButton,
            ArrowButton,
            CloudButton,
            CropButton,
            StampButton,
            PanButton,
            NavSelectButton,
            SelectTextButton,
            ZoomToolButton);
        _modes = new ModeButtonHighlight(
            this,
            _layout,
            SinglePageButton,
            ScrollingPagesButton,
            SplitVerticalButton,
            SplitHorizontalButton,
            OneFullPageButton);
        _attacher = new ToolAttacher(
            Dispatcher,
            _tools,
            _layout,
            () => _stamp,
            Report,
            CompleteCrop);
        _tools.Subscribe();
        _attacher.Subscribe();
        _highlight.Subscribe();
        _modes.Subscribe();
        _properties.Subscribe();
        _layout.PublishOpened();
        _chrome = new ChromeNavigationSync(
            PageField,
            PageLabel,
            () => _navigation.CurrentList,
            () => _navigation.CurrentTree,
            SaveButton,
            RenderModeButton,
            _layout);
        _openSave = new DocumentOpenSave(
            this,
            _documents,
            _tools,
            _layout,
            PersistAsync,
            _persistence,
            Report);
        _ = new ExtractPagesLaunch(this, ExtractPagesItem, _pages!, _layout, _openSave, Dispatcher, Report);
        _ = new SplitDocumentLaunch(this, SplitDocumentItem, _pages!, _layout, Report);
        _state.Subscribe();
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
        Loaded += OnLoaded;
        Closing += OnClosing;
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
        return _openSave.OpenDocumentAsync(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
    }

    public Task OpenDocumentAsync(string path)
    {
        return _openSave.OpenDocumentAsync(path);
    }

    public Task<IReadOnlyList<string>> RecentFilesAsync()
    {
        return RecentFiles.LoadAsync(_persistence);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        WindowBounds.ApplyState(this, _placement);
        try
        {
            await _splitters.LoadAsync(_persistence);
            if (_splitters.HasPaneWidth)
            {
                _paneWidth = _splitters.PaneWidth;
            }

            _layout.SetSplitRatio(_splitters.SplitRatio);
            ApplyPaneSplitter(PaneExpander.IsExpanded);
            _splittersLoaded = true;
            ShowBookmarkPages = await BookmarkShowPage.LoadAsync(_persistence);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Report(ex.Message);
        }

        DependencyPropertyDescriptor.FromProperty(ShowBookmarkPagesProperty, typeof(SurfaceHostWindow))
            .AddValueChanged(this, OnShowBookmarkPagesChanged);

        await _tools.SwitchAsync(SurfaceToolKind.Select, _persisting);
        try
        {
            _stamps.Load();
        }
        catch (IOException ex)
        {
            Report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            Report(ex.Message);
        }

        if (_afterTools is not null)
        {
            Report(_afterTools);
        }
    }

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        await _openSave.OpenAsync();
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        await _openSave.SaveAsync();
    }

    private void OnExit(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (_layout.CurrentPage() is PageSurface page)
        {
            page.DeleteSelected();
        }
    }

    private void OnFirstPage(object sender, RoutedEventArgs e)
    {
        _tools.ExitToIdle();
        if (_session is DocumentSession session && session.PageCount >= FirstPage)
        {
            ShowSelectedPage(session.IdentityAt(0));
        }
    }

    private void OnPageFieldKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        _tools.ExitToIdle();
        ApplyTypedPage();
        e.Handled = true;
    }

    private void OnPageField(object sender, RoutedEventArgs e)
    {
        _tools.ExitToIdle();
        ApplyTypedPage();
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        GoToBookmark(e.NewValue);
        _state.ApplyBookmarks();
    }

    private void OnBookmarkNew(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session || session.PageCount < FirstPage)
        {
            return;
        }

        var page = _chrome.VisualPage;
        if (page < FirstPage)
        {
            return;
        }

        var path = SelectedBookmarkPath();
        var created = new PdfBookmark(PdfBookmark.DefaultTitle, page, []);
        var next = PdfBookmark.InsertAfter(session.Bookmarks, path, created);
        int[] reselect;
        if (path is null)
        {
            reselect = [session.Bookmarks.Count];
        }
        else
        {
            reselect = [.. path];
            reselect[^1]++;
        }

        CommitBookmarks(session, next, reselect);
        CurrentBookmarkTree.UpdateLayout();
        if (CurrentBookmarkTree.SelectedItem is TreeViewItem item)
        {
            BeginRename(item);
        }
    }

    private void OnBookmarkRename(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession
            || CurrentBookmarkTree.SelectedItem is not TreeViewItem item)
        {
            return;
        }

        BeginRename(item);
    }

    private void OnBookmarkDelete(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session
            || SelectedBookmarkPath() is not int[] path)
        {
            return;
        }

        CommitBookmarks(session, PdfBookmark.Delete(session.Bookmarks, path), PathAfterDelete(session.Bookmarks, path));
    }

    private void OnBookmarkMoveUp(object sender, RoutedEventArgs e)
    {
        MoveSelectedBookmark(-1);
    }

    private void OnBookmarkMoveDown(object sender, RoutedEventArgs e)
    {
        MoveSelectedBookmark(1);
    }

    private void OnBookmarkIndent(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session
            || SelectedBookmarkPath() is not int[] path
            || path[^1] < 1)
        {
            return;
        }

        var parentPath = path[..^1];
        var previous = PdfBookmark.At(session.Bookmarks, [.. parentPath, path[^1] - 1]);
        var reselect = new int[path.Length + 1];
        for (var index = 0; index < parentPath.Length; index++)
        {
            reselect[index] = parentPath[index];
        }

        reselect[^2] = path[^1] - 1;
        reselect[^1] = previous.Children.Count;
        CommitBookmarks(session, PdfBookmark.Indent(session.Bookmarks, path), reselect);
    }

    private void OnBookmarkOutdent(object sender, RoutedEventArgs e)
    {
        if (_session is not DocumentSession session
            || SelectedBookmarkPath() is not int[] path
            || path.Length < 2)
        {
            return;
        }

        var reselect = new int[path.Length - 1];
        for (var index = 0; index < reselect.Length - 1; index++)
        {
            reselect[index] = path[index];
        }

        reselect[^1] = path[^2] + 1;
        CommitBookmarks(session, PdfBookmark.Outdent(session.Bookmarks, path), reselect);
    }

    private void OnBookmarkSetDestination(object sender, RoutedEventArgs e)
    {
        if (SelectedBookmarkPath() is not int[] path)
        {
            return;
        }

        SetBookmarkDestination(path);
    }

    private void OnShowBookmarkPagesChanged(object? sender, EventArgs e)
    {
        DiscardedTaskFault.Observe(
            PersistAsync(() => BookmarkShowPage.SaveAsync(_persistence, ShowBookmarkPages)),
            Dispatcher,
            Report);
    }

    private void SetBookmarkDestination(int[] path)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        var page = _chrome.VisualPage;
        if (page < FirstPage)
        {
            return;
        }

        CommitBookmarks(session, PdfBookmark.SetDestination(session.Bookmarks, path, page), SelectedBookmarkPath());
    }

    private bool CanSetBookmarkDestination()
    {
        return _chrome.VisualPage >= FirstPage;
    }

    private void SetBookmarkDestinationFromItem(TreeViewItem item)
    {
        if (PathOf(item) is not int[] path)
        {
            return;
        }

        SetBookmarkDestination(path);
    }

    private bool CanMoveBookmarkPage(TreeViewItem item)
    {
        return _session is DocumentSession session
            && PageMovePlacement.HasSourcePage(item.Tag is int page ? page : null, session.PageCount);
    }

    internal void MovePageFromItem(TreeViewItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_session is not DocumentSession session)
        {
            return;
        }

        int? sourcePage = item.Tag is int page ? page : null;
        var dialog = new MovePageDialog { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (!PageMovePlacement.TryResolve(
            sourcePage,
            dialog.Placement,
            dialog.PageText.Text,
            session.PageCount,
            out var sourceIndex,
            out var insertionIndex,
            out var error))
        {
            Report(error);
            return;
        }

        if (!session.MovePage(sourceIndex, insertionIndex))
        {
            Report(PageMovePlacement.NoOpMessage);
            return;
        }

        OnPagesMoved(this, EventArgs.Empty);
    }

    private void ApplyTypedPage()
    {
        if (_chrome.TryTypedPage(out var identity))
        {
            ShowSelectedPage(identity);
        }
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
        StepPage(-1);
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
        StepPage(1);
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
        _tools.ExitToIdle();
        if (_session is DocumentSession session && session.PageCount >= FirstPage)
        {
            ShowSelectedPage(session.IdentityAt(session.PageCount - 1));
        }
    }

    private void OnZoomIn(object sender, RoutedEventArgs e)
    {
        _layout.ZoomIn();
    }

    private void OnZoomOut(object sender, RoutedEventArgs e)
    {
        _layout.ZoomOut();
    }

    private void OnFitWidth(object sender, RoutedEventArgs e)
    {
        _layout.FitWidth();
    }

    private void OnSinglePage(object sender, RoutedEventArgs e)
    {
        _layout.ShowSinglePage();
        _layout.FocusPage();
    }

    private void OnSplitVertical(object sender, RoutedEventArgs e)
    {
        OpenSplit(vertical: true);
    }

    private void OnSplitHorizontal(object sender, RoutedEventArgs e)
    {
        OpenSplit(vertical: false);
    }

    private void OnOneFullPage(object sender, RoutedEventArgs e)
    {
        _layout.ShowOneFullPage();
    }

    private void OnScrollingPages(object sender, RoutedEventArgs e)
    {
        _layout.ShowContinuous();
        _layout.FocusPage();
    }

    private void OnRenderMode(object sender, RoutedEventArgs e)
    {
        if (!_layout.ToggleRenderMode())
        {
            return;
        }

        _chrome.SyncRenderMode();
    }

    private void OnSelectText(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.SelectText);
    }

    private void OnZoomTool(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Zoom);
    }

    private void OnPreviousView(object sender, RoutedEventArgs e)
    {
        if (!_layout.TryPreviousView(out var state))
        {
            return;
        }

        _tools.ExitToIdle();
        _layout.RestoreView(state);
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
        if (!_layout.TryNextView(out var state))
        {
            return;
        }

        _tools.ExitToIdle();
        _layout.RestoreView(state);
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
        if (_chrome.Refreshing || _pages?.Dragging == true || sender is not ListBox list || list.SelectedItem is not PageThumbnail thumb)
        {
            return;
        }

        NavigateToPage(thumb.Identity);
    }

    private void OnThumbnailGoToPage(int identity)
    {
        if (_chrome.Refreshing || _pages?.Dragging == true)
        {
            return;
        }

        NavigateToPage(identity);
    }

    private void NavigateToPage(int identity)
    {
        _tools.ExitToIdle();
        ShowSelectedPage(identity);
    }

    private void GoToBookmark(object? selected)
    {
        if (!_chrome.TrySelectedBookmark(selected, out var identity))
        {
            return;
        }

        NavigateToPage(identity);
    }

    private void OnPagesMoved(object? sender, EventArgs e)
    {
        EnsureThumbs();
        ApplyPageOrder();
        _layout.RefreshContinuous();
        _chrome.BeginRefresh();
        FillBookmarks();
        _chrome.EndRefresh();
        SyncFocusedChrome();
    }

    private void ShowSelectedPage(int page)
    {
        if (!_chrome.ShowPage(page))
        {
            return;
        }

        if (!CurrentBookmarkTree.IsKeyboardFocusWithin)
        {
            _layout.FocusPage();
        }
    }

    private void SyncFocusedChrome()
    {
        _chrome.SyncChrome();
        _state.ApplyBookmarks();
    }

    private void WatchPane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (_panes.Contains(pane))
        {
            return;
        }

        pane.Report = Report;
        pane.PageChanged += OnPaneChanged;
        _panes.Add(pane);
    }

    private void UnwatchPane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Report = null;
        pane.PageChanged -= OnPaneChanged;
        _panes.Remove(pane);
    }

    private void OnPaneChanged(object? sender, EventArgs e)
    {
        if (_layout.IsFocus(sender))
        {
            SyncFocusedChrome();
        }
    }

    private void OnPaneSessionChanged(object? sender, EventArgs e)
    {
        if (!_layout.IsFocus(sender))
        {
            return;
        }

        var previous = _session;
        BindSession();
        if (!ReferenceEquals(previous, _session))
        {
            FillNavigation();
        }

        SyncFocusedChrome();
    }

    private void OnLayoutSplitChanged(object? sender, EventArgs e)
    {
        BindSession();
        FillNavigation();
        SyncFocusedChrome();
        if (_session is null)
        {
            _chrome.ClearDocumentChrome();
        }
    }

    private void OnTabClosed(object? sender, DocumentSession session)
    {
        if (sender is not DocumentPane)
        {
            return;
        }

        if (!_documents.Contains(session))
        {
            _navigation.Release(session);
        }

        BindSession();
        if (_session is null)
        {
            FillNavigation();
            _chrome.ClearDocumentChrome();
            SyncFocusedChrome();
            return;
        }

        FillNavigation();
        SyncFocusedChrome();
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Select);
    }

    private void OnHand(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Hand);
    }

    private void OnRectangle(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Rectangle);
    }

    private void OnLine(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Line);
    }

    private void OnArrow(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Arrow);
    }

    private void OnCloud(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Cloud);
    }

    private void OnCrop(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Crop);
    }

    internal void CompleteCrop(int page, PageSurface surface, Rect crop)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (_layout.SessionOf(surface) is not DocumentSession session)
        {
            return;
        }

        DiscardedTaskFault.Observe(_openSave.OpenCropAsync(session, page, crop), Dispatcher, Report);
    }

    private void OnTextBox(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.TextBox);
    }

    private void OnTypewriter(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Typewriter);
    }

    private void OnCallout(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Callout);
    }

    private void SwitchTool(SurfaceToolKind kind)
    {
        DiscardedTaskFault.Observe(_tools.SwitchAsync(kind, _persisting), Dispatcher, Report);
    }

    private void OnStamp(object sender, RoutedEventArgs e)
    {
        try
        {
            StampPicker.Open(
                StampButton,
                _stamps.Load(),
                entry => DiscardedTaskFault.Observe(OnChooseStamp(entry), Dispatcher, Report),
                () => DiscardedTaskFault.Observe(OnImportStamp(), Dispatcher, Report));
            Report(string.Empty);
        }
        catch (IOException ex)
        {
            Report(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidDataException ex)
        {
            Report(ex.Message);
        }
    }

    private void OnHighlight(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.Highlight);
    }

    private void OnStrikeThrough(object sender, RoutedEventArgs e)
    {
        SwitchTool(SurfaceToolKind.StrikeThrough);
    }

    private async Task OnChooseStamp(StampEntry entry)
    {
        var started = new StampLoadStart(_stampLoads.Current, _tools.Kind, _session, _tools.Switching);
        try
        {
            if (_closed)
            {
                return;
            }

            started = new StampLoadStart(_stampLoads.Begin(), started.Kind, started.Session, started.Switching);
            var loaded = await _stampSta.Run(() => StampSource.From(entry), CancellationToken.None);
            await ApplyLoadedStampAsync(loaded, started);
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
            ShowStampFault(ex, started);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (InvalidDataException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (NotSupportedException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (FormatException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (InvalidOperationException ex)
        {
            ShowStampFault(ex, started);
        }
    }

    private async Task OnImportStamp()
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

        var started = new StampLoadStart(_stampLoads.Current, _tools.Kind, _session, _tools.Switching);
        try
        {
            var importing = ImportStampFileAsync(dialog.FileName);
            started = new StampLoadStart(_stampLoads.Current, started.Kind, started.Session, started.Switching);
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
            ShowStampFault(ex, started);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (InvalidDataException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (NotSupportedException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (FormatException ex)
        {
            ShowStampFault(ex, started);
        }
        catch (InvalidOperationException ex)
        {
            ShowStampFault(ex, started);
        }
    }

    internal async Task ImportStampFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (_closed)
        {
            return;
        }

        var started = new StampLoadStart(_stampLoads.Begin(), _tools.Kind, _session, _tools.Switching);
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
        await ApplyLoadedStampAsync(loaded, started);
    }

    private async Task ApplyLoadedStampAsync(StampSource loaded, StampLoadStart started)
    {
        if (!_stampLoads.Apply(started, _closed, _tools.Kind, _session, _tools.Switching))
        {
            return;
        }

        _stamp = loaded;
        await _tools.SwitchAsync(SurfaceToolKind.Stamp, _persisting);
        if (_closed)
        {
            return;
        }

        Report(string.Empty);
    }

    private void ShowStampFault(Exception exception, StampLoadStart started)
    {
        if (!_stampLoads.Apply(started, _closed, _tools.Kind, _session, _tools.Switching))
        {
            return;
        }

        Report(exception.Message);
    }

    private Task PersistAsync(Func<Task> work)
    {
        var run = PersistAfterAsync(_persisting, _tools.Switching, work);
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
            Report(string.Empty);
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Report(ex.Message);
        }
    }

    private void StepPage(int delta)
    {
        _tools.ExitToIdle();
        if (_session is DocumentSession session && session.TryStep(_chrome.PageNumber, delta, out var next))
        {
            ShowSelectedPage(next);
        }
    }

    private void EnsureThumbs()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _navigation.Ensure(session);
    }

    private void ApplyPageOrder()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _chrome.BeginRefresh();
        _navigation.ApplyOrder(session);
        _chrome.EndRefresh();
    }

    private void FillNavigation()
    {
        _chrome.BeginRefresh();
        _navigation.Show(_session);

        _chrome.EndRefresh();
    }

    private void FillBookmarks()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _navigation.BindBookmarks(session);
    }

    private TreeViewItem CreateBookmark(PdfBookmark bookmark, IReadOnlySet<PdfBookmark> outOfOrder)
    {
        var item = new TreeViewItem
        {
            Header = BookmarkHeader.Create(bookmark, outOfOrder.Contains(bookmark)),
            Tag = bookmark.Page,
            IsExpanded = true
        };
        item.ContextMenu = NavigationContextMenu.Create(
            new NavigationMenuCommand(
                SetToCurrentPageHeader,
                CanSetBookmarkDestination,
                () => SetBookmarkDestinationFromItem(item)),
            new NavigationMenuCommand(
                MovePageHeader,
                () => CanMoveBookmarkPage(item),
                () => MovePageFromItem(item)));
        foreach (var child in bookmark.Children)
        {
            item.Items.Add(CreateBookmark(child, outOfOrder));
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
            var text = _layout.SelectedText();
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
                Report(ex.Message);
            }

            return;
        }

        if (e.Key == Key.Space)
        {
            HoldSpace(e);
            return;
        }

        if (_layout.IsEditing)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            FinishEdit(e);
            return;
        }

        if (e.Key == Key.Escape)
        {
            EscapeToIdle(e);
            return;
        }

        if (e.Key == Key.Delete)
        {
            DeleteSelected(e);
            return;
        }

        if (e.Key is Key.PageDown or Key.Right)
        {
            StepPage(1);
            e.Handled = true;
            return;
        }

        if (e.Key is Key.PageUp or Key.Left)
        {
            StepPage(-1);
            e.Handled = true;
        }
    }

    private void HoldSpace(KeyEventArgs e)
    {
        if (_layout.IsEditing)
        {
            return;
        }

        _layout.SetSpace(true);
        e.Handled = true;
    }

    private void FinishEdit(KeyEventArgs e)
    {
        if (_layout.CurrentPage() is PageSurface page && page.Finish())
        {
            e.Handled = true;
        }
    }

    private void EscapeToIdle(KeyEventArgs e)
    {
        if (_pages?.Dragging == true)
        {
            _pages.Cancel();
            e.Handled = true;
            return;
        }

        if (!_attacher.CancelPendingStroke())
        {
            _tools.ExitToIdle();
        }

        e.Handled = true;
    }

    private void DeleteSelected(KeyEventArgs e)
    {
        if (_layout.CurrentPage() is PageSurface page && page.DeleteSelected())
        {
            e.Handled = true;
        }
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space)
        {
            return;
        }

        _layout.SetSpace(false);
        e.Handled = true;
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closeReady)
        {
            Closing -= OnClosing;
            return;
        }

        e.Cancel = true;
        if (_closed)
        {
            return;
        }

        _closed = true;
        var bounds = WindowBounds.Read(this);
        var paneWidth = CurrentPaneWidth();
        var splitRatio = _layout.CurrentSplitRatio();
        _placementSaved = CloseWindowAsync(bounds, paneWidth, splitRatio);
        try
        {
            await _placementSaved;
        }
        catch (ArgumentException ex)
        {
            Report(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Report(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            Report(ex.Message);
        }
        finally
        {
            _closeReady = true;
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    private async Task CloseWindowAsync(
        (double Left, double Top, double Width, double Height, string State) bounds,
        double paneWidth,
        double splitRatio)
    {
        _properties.Unsubscribe();
        _highlight.Unsubscribe();
        _modes.Unsubscribe();
        _attacher.Unsubscribe();
        _tools.Unsubscribe();
        _state.Unsubscribe();
        _layout.PaneOpened -= WatchPane;
        _layout.PaneClosed -= UnwatchPane;
        _layout.SessionChanged -= OnPaneSessionChanged;
        _layout.TabClosed -= OnTabClosed;
        _layout.SplitChanged -= OnLayoutSplitChanged;
        WatchFileOrder(_session, null);
        foreach (var pane in _panes.ToArray())
        {
            UnwatchPane(pane);
        }

        PaneExpander.Expanded -= OnPaneExpanded;
        PaneExpander.Collapsed -= OnPaneCollapsed;
        PaneSplitter.DragCompleted -= OnPaneSplitterDragCompleted;
        if (_pages is not null)
        {
            _pages.Moved -= OnPagesMoved;
            _pages.Cancel();
        }

        _navigation.Clear();

        try
        {
            await _persisting;
        }
        catch (Exception ex) when (PersistenceFault.Is(ex))
        {
            Report(ex.Message);
        }

        _layout.ApplyMode(ChromeViewMode.SinglePage);
        _layout.Dispose();
        _layout.FinishRemaining();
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

    private double CurrentPaneWidth()
    {
        if (PaneExpander.IsExpanded)
        {
            return PaneSplitterLayout.ReadWidth(PaneColumn, _paneWidth);
        }

        return _paneWidth;
    }

    private double ThemeSize(string key)
    {
        return (double)FindResource(key);
    }

    private void OpenSplit(bool vertical)
    {
        if (!_layout.ApplyMode(vertical ? ChromeViewMode.SplitVertical : ChromeViewMode.SplitHorizontal))
        {
            return;
        }

        _layout.FocusPage();
    }

    private void BindSession()
    {
        var previous = _session;
        _session = _layout.FocusSession;
        WatchFileOrder(previous, _session);
    }

    private void WatchFileOrder(DocumentSession? previous, DocumentSession? next)
    {
        if (ReferenceEquals(previous, next))
        {
            return;
        }

        if (previous is not null)
        {
            previous.FileOrderRebound -= OnFileOrderRebound;
        }

        if (next is not null)
        {
            next.FileOrderRebound += OnFileOrderRebound;
        }
    }

    private void OnFileOrderRebound(IReadOnlyDictionary<int, int> rebound)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        foreach (var pane in _panes)
        {
            if (pane.Session is DocumentSession open
                && ReferenceEquals(open, session)
                && rebound.TryGetValue(pane.Number, out var page))
            {
                pane.Show(session, page, record: false);
            }
        }

        FillNavigation();
        SyncFocusedChrome();
    }

    private void MoveSelectedBookmark(int delta)
    {
        if (_session is not DocumentSession session
            || SelectedBookmarkPath() is not int[] path)
        {
            return;
        }

        var next = delta < 0 ? PdfBookmark.MoveUp(session.Bookmarks, path) : PdfBookmark.MoveDown(session.Bookmarks, path);
        var reselect = (int[])path.Clone();
        reselect[^1] += delta;
        CommitBookmarks(session, next, reselect);
    }

    private void CommitBookmarks(DocumentSession session, IReadOnlyList<PdfBookmark> bookmarks, int[]? reselect)
    {
        session.SetBookmarks(bookmarks);
        if (!ReferenceEquals(_session, session))
        {
            return;
        }

        _chrome.BeginRefresh();
        FillBookmarks();
        if (reselect is not null && BookmarkAt(reselect) is TreeViewItem item)
        {
            item.IsSelected = true;
        }

        _chrome.EndRefresh();
        _state.ApplyBookmarks();
    }

    private void BeginRename(TreeViewItem item)
    {
        CancelRename();
        if (item.Header is not BookmarkHeader header)
        {
            return;
        }

        _renaming = item;
        _renameTitle = header.Title;
        var edit = header.BeginEdit();
        edit.LostFocus += OnRenameLostFocus;
        edit.KeyDown += OnRenameKeyDown;
        item.ApplyTemplate();
        item.UpdateLayout();
        Keyboard.Focus(edit);
        edit.SelectAll();
    }

    private void OnRenameLostFocus(object sender, RoutedEventArgs e)
    {
        FinishRename(commit: true);
    }

    private void OnRenameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            FinishRename(commit: true);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            CancelRename();
            e.Handled = true;
        }
    }

    private void FinishRename(bool commit)
    {
        if (_renaming is not TreeViewItem item
            || item.Header is not BookmarkHeader header
            || header.Editor is not TextBox edit)
        {
            return;
        }

        var title = edit.Text;
        var original = _renameTitle ?? string.Empty;
        edit.LostFocus -= OnRenameLostFocus;
        edit.KeyDown -= OnRenameKeyDown;
        header.EndEdit();
        _renaming = null;
        _renameTitle = null;
        if (!commit || title == original || _session is not DocumentSession session || PathOf(item) is not int[] path)
        {
            return;
        }

        CommitBookmarks(session, PdfBookmark.Rename(session.Bookmarks, path, title), path);
    }

    private void CancelRename()
    {
        FinishRename(commit: false);
    }

    private int[]? SelectedBookmarkPath()
    {
        return CurrentBookmarkTree.SelectedItem is TreeViewItem item ? PathOf(item) : null;
    }

    private static int[]? PathOf(TreeViewItem item)
    {
        var path = new List<int>();
        TreeViewItem? current = item;
        while (current is not null)
        {
            if (ItemsControl.ItemsControlFromItemContainer(current) is not ItemsControl parent)
            {
                return null;
            }

            var index = parent.Items.IndexOf(current);
            if (index < 0)
            {
                return null;
            }

            path.Add(index);
            current = parent as TreeViewItem;
        }

        path.Reverse();
        return [.. path];
    }

    private TreeViewItem? BookmarkAt(int[] path)
    {
        ItemsControl current = CurrentBookmarkTree;
        TreeViewItem? item = null;
        foreach (var index in path)
        {
            if (index < 0 || index >= current.Items.Count || current.Items[index] is not TreeViewItem next)
            {
                return null;
            }

            item = next;
            current = next;
        }

        return item;
    }

    private static int[]? PathAfterDelete(IReadOnlyList<PdfBookmark> roots, int[] path)
    {
        var siblings = path.Length == 1 ? roots : PdfBookmark.At(roots, path[..^1]).Children;
        if (path[^1] + 1 < siblings.Count)
        {
            return path;
        }

        if (path[^1] > 0)
        {
            var previous = (int[])path.Clone();
            previous[^1]--;
            return previous;
        }

        return path.Length == 1 ? null : path[..^1];
    }

}
