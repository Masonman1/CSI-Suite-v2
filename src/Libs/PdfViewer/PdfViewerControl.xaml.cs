using System.Globalization;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using Common.Core;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PdfViewer;

public sealed partial class PdfViewerControl : UserControl, IDisposable
{
    private const double MinZoom = 0.25;
    internal const double MaxZoom = 8;
    private const double WheelFactor = 1.1;

    private enum SplitKind
    {
        None,
        Vertical,
        Horizontal,
    }
    public static readonly double OutlinePaneWidth = 180;
    public static readonly double OutlineMinWidth = 0;
    public static readonly double CanvasMinWidth = 180;
    public static readonly double SplitterWidth = 4;
    public static readonly Thickness CanvasInset = new(SplitterWidth, 0, 0, 0);
    public static readonly double NavigationIconSize = 24;
    public static readonly double NavigationBarHeight = 32;
    public static readonly double PageNumberWidth = 128;
    public static readonly Thickness NavigationGroupMargin = new(6, 0, 6, 0);

    private static readonly IReadOnlyList<PdfBookmark> EmptyBookmarks = Array.Empty<PdfBookmark>();

    private static readonly DependencyPropertyKey BookmarksPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Bookmarks),
            typeof(IReadOnlyList<PdfBookmark>),
            typeof(PdfViewerControl),
            new PropertyMetadata(EmptyBookmarks));

    public static readonly DependencyProperty BookmarksProperty = BookmarksPropertyKey.DependencyProperty;

    public static readonly DependencyProperty PageNumberProperty = DependencyProperty.Register(
        nameof(PageNumber),
        typeof(string),
        typeof(PdfViewerControl),
        new FrameworkPropertyMetadata(string.Empty, OnPageNumberChanged));

    public static readonly DependencyProperty CommandsProperty = DependencyProperty.Register(
        nameof(Commands),
        typeof(ViewerCommands),
        typeof(PdfViewerControl),
        new PropertyMetadata(null));

    private readonly PdfPageRenderer _renderer = new();
    private readonly VectorPage _vector = new();
    private readonly PagePane _primary;
    private readonly PagePane _secondary;
    private readonly CropMode _crop = new();
    private readonly MarkupMode _markup = new();
    private readonly PageSlot _highlightSlot;
    private readonly PageSlot _markupSlot;
    private readonly PageSlot _secondaryPlate;
    private readonly TextMarkupEditor _editor;
    private readonly OutlineDrag _drag = new();
    private readonly OutlineRename _rename;
    private readonly OutlineMenus _menus;

    private PagePane _active;
    private EventHandler? _primaryLayout;
    private EventHandler? _secondaryLayout;

    private readonly ContinuousScrollTool _scroll;
    private readonly PanTool _pan;
    private readonly SelectTool _select;
    private readonly SelectTextTool _text;
    private readonly ZoomTool _zoom;
    private readonly PointerGate _pointer;
    private IPointerTool _currentTool;
    private SplitKind _split = SplitKind.None;
    private int _bookmarkRefresh;
    private bool _disposed;
    private bool _ctrl;
    private bool _shift;
    private UIPersistence? _markupDefaults;
    private MarkupDefaultValues? _pendingDefaults;
    private bool _writingDefaults;
    private bool _pageNumberEdit;
    private Cursor? _highlightCursor;
    private bool? _highlightFreeDrag;
    private string? _sourcePath;
    private int _characterPage = -1;
    private IReadOnlyList<Rect> _characters = Array.Empty<Rect>();

    public PdfViewerControl()
    {
        InitializeComponent();
        _primary = new PagePane(Viewport, PageImage, Dispatcher, SetZoom, GoToPage);
        _secondary = new PagePane(SecondaryViewport, SecondaryPageImage, Dispatcher, SetZoom, GoToPage);
        _active = _primary;
        _rename = new OutlineRename((bookmark, title) => RenameBookmark(bookmark, title));
        _menus = new OutlineMenus(
            CanEditBookmarks,
            parent => AddBookmark(parent, PdfBookmark.DefaultTitle, CurrentPage),
            bookmark => _rename.Begin(Outline, bookmark, CanEditBookmarks()),
            DeleteBookmark);
        _highlightSlot = new PageSlot();
        _highlightSlot.Children.Add(PagePlate.Create());
        HighlightLayer = new HighlightOverlay();
        _highlightSlot.Children.Add(HighlightLayer);
        PageHost.Children.Insert(0, _highlightSlot);
        _markupSlot = new PageSlot();
        MarkupLayer = new MarkupOverlay();
        _markupSlot.Children.Add(MarkupLayer);
        PageHost.Children.Add(_markupSlot);
        CropLayer = new CropOverlay();
        PageHost.Children.Add(CropLayer);
        _editor = new TextMarkupEditor(CommitText);
        _scroll = new ContinuousScrollTool(GoToPage, () => PageCount);
        Func<PagePane, bool> active = pane => ReferenceEquals(pane, _active);
        _pan = new PanTool(_primary, _secondary, _scroll, active, WheelZoom, ClickPage);
        _select = new SelectTool(_secondary, _scroll, active, WheelZoom, ChooseBand);
        _text = new SelectTextTool(
            _secondary,
            _scroll,
            active,
            WheelZoom,
            ControlDown,
            () => _editor.IsOpen,
            () => _renderer.CopyDocument(),
            () => PageCount);
        _zoom = new ZoomTool(WheelFactor, ZoomAt, ControlDown, _scroll, active, WheelZoom);
        _currentTool = _pan;
        _pointer = new PointerGate(
            () => _currentTool,
            _primary,
            PageImage,
            _crop,
            CropLayer,
            _markup,
            ApplyMarkup,
            OpenEditor,
            SchedulePlacement,
            ExtendDown,
            HighlightGlyphs);
        MarkupProperties = new MarkupPropertySurface();
        MarkupProperties.Bind(OnSurfaceColor, OnSurfaceThickness, OnSurfaceOpacity, OnSurfaceEnds, OnSurfaceHead, OnSurfaceHeadSize, OnSurfaceFontSize, OnSurfaceShape, OnSurfaceStyle);
        MarkupTool = new MarkupToolState(new ViewerCommand(CancelMarkup));
        PublishProperties();
        PageHost.Children.Add(_select.PrimaryOverlay);
        PageHost.Children.Add(_text.PrimaryOverlay);
        var secondaryHost = (Panel)SecondaryPageImage.Parent;
        _secondaryPlate = new PageSlot();
        _secondaryPlate.Children.Add(PagePlate.Create());
        secondaryHost.Children.Insert(0, _secondaryPlate);
        secondaryHost.Children.Add(_select.SecondaryOverlay);
        secondaryHost.Children.Add(_text.SecondaryOverlay);
        Wire(_primary, true);
        Wire(_secondary, false);
        Outline.PreviewMouseLeftButtonDown += OnOutlinePress;
        Outline.PreviewMouseMove += OnOutlineDrag;
        Outline.PreviewMouseLeftButtonUp += OnOutlineRelease;
        Outline.PreviewMouseRightButtonDown += OnOutlineMenu;
        Outline.DragOver += OnOutlineDragOver;
        Outline.Drop += OnOutlineDrop;
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewKeyUp += OnPreviewKeyUp;
        ApplyPointers();
        Commands = new ViewerCommands
        {
            PanCommand = new ViewerCommand(UsePan),
            SelectCommand = new ViewerCommand(() => SetTool(_select)),
            SelectTextCommand = new ViewerCommand(() => SetTool(_text)),
            ZoomToolCommand = new ViewerCommand(() => SetTool(_zoom)),
            FirstPageCommand = new ViewerCommand(() => GoToPage(_active, _active.FirstPage())),
            PreviousPageCommand = new ViewerCommand(() => GoToPage(_active, _active.PreviousPage())),
            NextPageCommand = new ViewerCommand(() => GoToPage(_active, _active.NextPage())),
            LastPageCommand = new ViewerCommand(() => GoToPage(_active, _active.LastPage(PageCount))),
            PreviousViewCommand = new ViewerCommand(() => Travel(_active, true)),
            NextViewCommand = new ViewerCommand(() => Travel(_active, false)),
            UnsplitCommand = new ViewerCommand(() => Split(SplitKind.None)),
            SplitVerticalCommand = new ViewerCommand(() => Split(SplitKind.Vertical)),
            SplitHorizontalCommand = new ViewerCommand(() => Split(SplitKind.Horizontal)),
            OneFullPageCommand = new ViewerCommand(() => FitPage(_active)),
            ScrollingPagesCommand = new ViewerCommand(ToggleScrolling),
            ClosePrimaryCommand = new ViewerCommand(() => PaneClose.Primary(
                () => _split != SplitKind.None,
                PromoteSecondary,
                () => Split(SplitKind.None))),
            CloseSecondaryCommand = new ViewerCommand(() => PaneClose.Secondary(() => Split(SplitKind.None))),
        };
    }

    internal int SecondaryPage => _secondary.Page;

    internal Rect SelectionBand => _select.Band;

    internal int TextHighlightCount => _text.HighlightCount;

    internal MarkupOverlay MarkupLayer { get; }

    internal HighlightOverlay HighlightLayer { get; }

    public MarkupPropertySurface MarkupProperties { get; }

    public MarkupToolState MarkupTool { get; }

    internal CropOverlay CropLayer { get; }

    public int PageCount => _renderer.PageCount;

    public IReadOnlyList<PdfBookmark> Bookmarks =>
        (IReadOnlyList<PdfBookmark>)GetValue(BookmarksProperty);

    public int CurrentPage
    {
        get => _primary.Page;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (value < 1 || value > PageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            GoToPage(_primary, value);
        }
    }

    public string PageNumber
    {
        get => (string)GetValue(PageNumberProperty);
        set => SetValue(PageNumberProperty, value ?? string.Empty);
    }

    public double Zoom
    {
        get => _primary.Zoom;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (double.IsNaN(value) || value < MinZoom || value > MaxZoom)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            ChangeZoom(_primary, value);
        }
    }

    public ViewerCommands Commands
    {
        get => (ViewerCommands)GetValue(CommandsProperty);
        private set => SetValue(CommandsProperty, value);
    }

    // Page space: top-left of the current page, Y down, DIPs at zoom 1.
    public event EventHandler<Rect>? CropConfirmed;

    public event EventHandler<byte[]>? CropCompleted;

    public event EventHandler<PersistenceFault>? PersistenceFault;

    internal byte[] CreateCroppedPdf(Rect pageRectangle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        return PdfPageCropper.Crop(_renderer.CopyDocument(), _primary.Page, pageRectangle);
    }

    public void RenameBookmark(PdfBookmark bookmark, string title)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bookmark);
        ArgumentNullException.ThrowIfNull(title);
        EnsureDocument();
        ShowBookmarks(PdfBookmarkEdits.Rename(Bookmarks, bookmark, title));
    }

    public void DeleteBookmark(PdfBookmark bookmark)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bookmark);
        EnsureDocument();
        ShowBookmarks(PdfBookmarkEdits.Delete(Bookmarks, bookmark));
    }

    public void AddBookmark(PdfBookmark? parent, string title, int? page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(title);
        EnsureDocument();
        if (page is int number && (number < 1 || number > PageCount))
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        ShowBookmarks(PdfBookmarkEdits.Add(Bookmarks, parent, title, page));
    }

    public void ReparentBookmark(PdfBookmark bookmark, PdfBookmark? parent)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bookmark);
        EnsureDocument();
        ShowBookmarks(PdfBookmarkEdits.Reparent(Bookmarks, bookmark, parent));
    }

    public byte[] Save()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        return PdfOutlineWriter.Write(_renderer.CopyDocument(), Bookmarks);
    }

    public IReadOnlyList<string> SplitByPage(string? path = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var source = string.IsNullOrWhiteSpace(path) ? _sourcePath : path;
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        }

        return PdfPageSplitter.Split(source);
    }

    public byte[] ExtractPages(params int[] pageNumbers)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        return PdfPageExtractor.Extract(_renderer.CopyDocument(), pageNumbers);
    }

    public void ExtractPages(string path, params int[] pageNumbers)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        File.WriteAllBytes(path, ExtractPages(pageNumbers));
    }

    internal Color MarkupColor
    {
        get => _markup.Color;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _markup.Color = value;
            ApplyMarkup();
        }
    }

    internal double MarkupFontSize
    {
        get => _markup.FontSize;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _markup.FontSize = value;
            ApplyMarkup();
        }
    }

    internal double MarkupThickness
    {
        get => _markup.Thickness;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _markup.Thickness = value;
            ApplyMarkup();
        }
    }

    internal double MarkupOpacity
    {
        get => _markup.Opacity;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _markup.Opacity = value;
            ApplyMarkup();
        }
    }

    internal IReadOnlyList<PdfMarkup> SelectedMarkups
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _markup.Selected;
        }
    }

    internal IReadOnlyList<TextMarkup> SelectedText
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _markup.SelectedText;
        }
    }

    internal IReadOnlyList<CalloutMarkup> SelectedCallouts
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _markup.SelectedCallouts;
        }
    }

    internal IReadOnlyList<CloudMarkup> SelectedClouds
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _markup.SelectedClouds;
        }
    }

    public async Task RestoreMarkupDefaultsAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(store);
        _markupDefaults = store;
        var loaded = await MarkupDefaults.LoadAsync(store, CurrentDefaults(), cancellationToken).ConfigureAwait(false);
        if (Dispatcher.CheckAccess())
        {
            ApplyDefaults(loaded);
            return;
        }

        await Dispatcher.InvokeAsync(() => ApplyDefaults(loaded));
    }

    internal IReadOnlyList<PdfMarkup> MarkupsOn(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsurePage(page);
        return _markup.On(page);
    }

    internal IReadOnlyList<TextMarkup> TextMarkupsOn(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsurePage(page);
        return _markup.TextOn(page);
    }

    internal IReadOnlyList<StampMarkup> StampsOn(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsurePage(page);
        return _markup.StampsOn(page);
    }

    internal IReadOnlyList<CalloutMarkup> CalloutsOn(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsurePage(page);
        return _markup.CalloutsOn(page);
    }

    internal IReadOnlyList<CloudMarkup> CloudsOn(int page)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsurePage(page);
        return _markup.CloudsOn(page);
    }

    public void BeginLine()
    {
        BeginMarkup(() => _markup.Begin(MarkupKind.Line));
    }

    public void BeginArrow()
    {
        BeginMarkup(() => _markup.Begin(MarkupKind.Arrow));
    }

    public void BeginRectangle()
    {
        BeginMarkup(() => _markup.Begin(MarkupKind.Rectangle));
    }

    public void BeginHighlight()
    {
        _highlightCursor = null;
        _highlightFreeDrag = null;
        BeginMarkup(() => _markup.Begin(MarkupKind.Highlight));
    }

    public void BeginCallout()
    {
        BeginMarkup(() => _markup.BeginCallout());
    }

    public void BeginCloud()
    {
        BeginMarkup(() => _markup.BeginCloud());
    }

    public void BeginTypewriter()
    {
        BeginMarkup(() => _markup.BeginText(TextMarkupKind.Typewriter));
    }

    public void BeginTextBox()
    {
        BeginMarkup(() => _markup.BeginText(TextMarkupKind.TextBox));
    }

    public void BeginApprovedStamp()
    {
        BeginMarkup(() => _markup.BeginStamp(StampKind.Approved));
    }

    public void BeginDraftStamp()
    {
        BeginMarkup(() => _markup.BeginStamp(StampKind.Draft));
    }

    public void BeginConfidentialStamp()
    {
        BeginMarkup(() => _markup.BeginStamp(StampKind.Confidential));
    }

    public void BeginFinalStamp()
    {
        BeginMarkup(() => _markup.BeginStamp(StampKind.Final));
    }

    public void BeginImageStamp(BitmapSource image)
    {
        var frozen = StampMarkup.Freeze(image);
        BeginMarkup(() => _markup.BeginImageStamp(frozen));
    }

    private void BeginMarkup(Action begin)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        _rename.Close();
        CloseTextEditor();
        ReleasePointerCapture(_crop.Stop());
        _crop.Apply(CropLayer, _primary.Zoom);
        begin();
        ApplyMarkup();
        Focus();
    }

    public void BeginCrop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        _rename.Close();
        CloseTextEditor();
        ReleasePointerCapture(_markup.Cancel());
        ApplyMarkup();
        var ended = _crop.Begin();
        _crop.Apply(CropLayer, _primary.Zoom);
        ReleasePointerCapture(ended);
        Focus();
    }

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _renderer.Load(path);
        _vector.Open(path);
        _sourcePath = path;
        _characterPage = -1;
        _characters = Array.Empty<Rect>();
        Split(SplitKind.None);
        _primary.History.Clear();
        _secondary.History.Clear();
        _secondary.DisableContinuous();
        _secondary.SetPage(0);
        _secondary.SetZoom(1);
        _secondary.PaintPending = false;
        _secondary.Offsets.Clear();
        _secondary.Ready.Reset();
        _secondary.Detail.Cancel();
        _secondary.Scale.Cancel();
        _secondary.Scale.Clear(SecondaryPageImage);
        _primary.SetZoom(1);
        CloseTextEditor();
        var ended = _crop.Stop();
        ReleasePointerCapture(_markup.Clear() || ended);
        ShowBookmarks(_renderer.Bookmarks);
        _primary.Ready.Reset();
        _primary.Detail.Cancel();
        _primary.Scale.Cancel();
        _primary.Scale.Apply(PageImage, _primary.Zoom);
        ShowPage(_primary, PageCount == 0 ? 0 : 1);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sourcePath = null;
        _currentTool.OnDeactivated();
        CloseTextEditor();
        _crop.Stop();
        _markup.Clear();
        ShowBookmarks(EmptyBookmarks);
        Outline.IsVisibleChanged -= OnOutlineVisibilityChanged;
        Outline.SelectedItemChanged -= OnBookmarkSelected;
        Outline.PreviewMouseLeftButtonDown -= OnOutlinePress;
        Outline.PreviewMouseMove -= OnOutlineDrag;
        Outline.PreviewMouseLeftButtonUp -= OnOutlineRelease;
        Outline.PreviewMouseRightButtonDown -= OnOutlineMenu;
        Outline.DragOver -= OnOutlineDragOver;
        Outline.Drop -= OnOutlineDrop;
        _menus.Close();
        AddRootItem.Click -= OnAddRoot;
        Unwire(_primary, true);
        Unwire(_secondary, false);
        PreviewKeyDown -= OnPreviewKeyDown;
        PreviewKeyUp -= OnPreviewKeyUp;
        ApplyMarkup();
        _crop.Apply(CropLayer, _primary.Zoom);
        _primary.Scale.Clear(PageImage);
        _secondary.Scale.Clear(SecondaryPageImage);
        _primary.Dispose();
        _secondary.Dispose();
        _vector.Dispose();
        _renderer.Dispose();
    }

    private bool CanEditBookmarks()
    {
        return !_disposed && !_crop.IsActive && PageCount > 0;
    }

    private void EnsureDocument()
    {
        if (PageCount == 0)
        {
            throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        }
    }

    private void EnsurePage(int page)
    {
        EnsureDocument();
        if (page < 1 || page > PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }
    }

    private void ShowBookmarks(IReadOnlyList<PdfBookmark> bookmarks)
    {
        _rename.Close();
        _bookmarkRefresh++;
        try
        {
            SetValue(BookmarksPropertyKey, bookmarks);
            Outline.ItemsSource = bookmarks;
            Outline.Visibility = bookmarks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        finally
        {
            _bookmarkRefresh--;
        }

        OutlineTree.Select(Outline, bookmarks, _primary.Page);
        UpdateTabs();
    }

    private void OnOutlineVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!Outline.IsVisible)
        {
            OutlineColumn.Width = new GridLength(0);
            return;
        }

        if (OutlineColumn.Width.GridUnitType == GridUnitType.Pixel && OutlineColumn.Width.Value > 0)
        {
            return;
        }

        OutlineColumn.Width = new GridLength(OutlinePaneWidth);
    }

    private void OnAddRoot(object sender, RoutedEventArgs e)
    {
        _menus.AddRoot();
    }

    private void OnPageMenu(object sender, ContextMenuEventArgs e)
    {
        _menus.PageOpening(e);
    }

    private void OnOutlineMenu(object sender, MouseButtonEventArgs e)
    {
        _menus.OutlineOpening(Outline, e, _crop.IsActive);
    }

    private void OnOutlinePress(object sender, MouseButtonEventArgs e)
    {
        _drag.Press(Outline, e, _crop.IsActive);
    }

    private void OnOutlineDrag(object sender, MouseEventArgs e)
    {
        _drag.Drag(Outline, e, _crop.IsActive);
    }

    private void OnOutlineRelease(object sender, MouseButtonEventArgs e)
    {
        _drag.Release(e);
    }

    private void OnOutlineDragOver(object sender, DragEventArgs e)
    {
        _drag.DragOver(e, Bookmarks, _disposed || _crop.IsActive);
    }

    private void OnOutlineDrop(object sender, DragEventArgs e)
    {
        _drag.Drop(e, Bookmarks, _disposed || _crop.IsActive, ReparentBookmark);
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_disposed || _bookmarkRefresh > 0)
        {
            return;
        }

        if (e.NewValue is PdfBookmark bookmark
            && bookmark.Page is int page
            && page >= 1
            && page <= PageCount)
        {
            GoToPage(_active, page);
        }
    }

    private void OnViewportSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var pane = PaneFrom(sender);
        if (_disposed)
        {
            return;
        }

        if (pane.PaintPending)
        {
            PaintAfterLayout(pane);
            return;
        }

        if (pane.LayoutDepth > 0
            || pane.Page < 1
            || pane.Ready.BasedPage != pane.Page
            || pane.Viewport.ViewportWidth <= 0
            || pane.Viewport.ViewportHeight <= 0)
        {
            return;
        }

        RefreshShown(pane);
    }

    private void RefreshShown(PagePane pane)
    {
        pane.LayoutDepth++;
        try
        {
            var pending = pane.Offsets.HasValue;
            var horizontal = pane.HorizontalOffset;
            var vertical = pane.VerticalOffset;
            pane.Scale.Apply(pane.PageImage, pane.Zoom);
            ShowPage(pane, pane.Page);
            if (pending)
            {
                return;
            }

            pane.ScrollTo(horizontal, vertical);
        }
        finally
        {
            pane.LayoutDepth--;
        }
    }

    private void PaintAfterLayout(PagePane pane)
    {
        pane.LayoutDepth++;
        try
        {
            ShowPage(pane, pane.Page);
        }
        finally
        {
            pane.LayoutDepth--;
        }
    }

    private void ShowPage(PagePane pane, int page)
    {
        if (_disposed || pane.ShowDepth > 0)
        {
            return;
        }

        pane.ShowDepth++;
        try
        {
            var pageChanged = pane.Page != page;
            pane.SetPage(page);
            if (pageChanged)
            {
                _text.OnPageChanged(pane);
            }

            UpdateTab(pane);
            if (ReferenceEquals(pane, _active))
            {
                PublishPageNumber();
            }

            if (pane == _primary)
            {
                if (pageChanged)
                {
                    CloseTextEditor();
                    _markup.ClearSelection();
                    if (_crop.IsActive)
                    {
                        ReleasePointerCapture(_crop.ClearRectangle());
                    }

                    ReleasePointerCapture(_markup.CancelDraft());
                }

                OutlineTree.Select(Outline, Bookmarks, page);
                ApplyMarkup();
                _crop.Apply(CropLayer, pane.Zoom);
            }

            if (pane.Ready.TryApply(
                pane.Page,
                pane.Zoom,
                pane.PaintPending,
                pane.PageImage,
                pane.Scale,
                pane.Detail,
                new Size(pane.Viewport.ViewportWidth, pane.Viewport.ViewportHeight),
                pane.ScrollPosition,
                () =>
                {
                    SyncUnderlay(pane);
                    if (pane == _primary)
                    {
                        ApplyMarkup();
                        _crop.Apply(CropLayer, pane.Zoom);
                    }
                },
                (shown, viewZoom) => Sharpen(pane, shown, viewZoom)))
            {
                pane.Offsets.Apply(pane.Viewport);
                return;
            }

            if (page < 1)
            {
                pane.PaintPending = false;
                pane.Offsets.Clear();
                pane.Ready.ClearBase();
                pane.Detail.Cancel();
                pane.Scale.Clear(pane.PageImage);
                SyncUnderlay(pane);
                if (pane == _primary)
                {
                    ApplyMarkup();
                    _crop.Apply(CropLayer, pane.Zoom);
                }

                return;
            }

            if (pane.LayoutDepth == 0 && IsLoaded && (pane.Viewport.ViewportWidth <= 0 || pane.Viewport.ViewportHeight <= 0))
            {
                UpdateLayout();
            }

            if (pane.Viewport.ViewportWidth <= 0 || pane.Viewport.ViewportHeight <= 0)
            {
                pane.PaintPending = true;
                return;
            }

            if (pane.Ready.BasedPage == page && pane.Scale.RenderedZoom > 0)
            {
                ScheduleSharpen(pane);
                pane.Offsets.Apply(pane.Viewport);
                return;
            }

            if (TryShowVector(pane, page))
            {
                pane.Offsets.Apply(pane.Viewport);
                return;
            }

            pane.Detail.Cancel();
            pane.Scale.Cancel();
            pane.Ready.ClearBase();
            pane.PaintPending = false;
            var dips = _renderer.PageDipSize(page);
            var pageSize = new Size(dips.Width, dips.Height);
            var requested = page;
            pane.Detail.Start(_renderer, requested, PageImageScale.FirstZoom, null, image =>
            {
                pane.Ready.StoreBase(image, pageSize, PageImageScale.FirstZoom, requested);
                ShowPage(pane, pane.Page);
            });
        }
        finally
        {
            pane.ShowDepth--;
        }
    }

    private bool TryShowVector(PagePane pane, int page)
    {
        if (!_vector.TryPage(page, out var drawing, out var size))
        {
            return false;
        }

        pane.Detail.Cancel();
        pane.PaintPending = false;
        pane.Scale.ShowDrawing(pane.PageImage, drawing, size, pane.Zoom);
        pane.Ready.Hold(page);
        SyncUnderlay(pane);
        if (pane == _primary)
        {
            ApplyMarkup();
            _crop.Apply(CropLayer, pane.Zoom);
        }

        return true;
    }

    private void Sharpen(PagePane pane, int page, double viewZoom)
    {
        pane.Ready.Sharpen(
            page,
            viewZoom,
            pane.Page,
            pane.Zoom,
            _disposed,
            _renderer,
            pane.Scale,
            pane.Detail,
            new Size(pane.Viewport.ViewportWidth, pane.Viewport.ViewportHeight),
            pane.ScrollPosition,
            () => ShowPage(pane, pane.Page));
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            _ctrl = true;
            ApplyPointers();
            return;
        }

        if (e.Key is Key.LeftShift or Key.RightShift)
        {
            _shift = true;
            return;
        }

        if (e.Key == Key.Enter && PageNumberBox.IsKeyboardFocusWithin)
        {
            CommitPageNumber();
            e.Handled = true;
            return;
        }

        if (_currentTool.TryCopy(e))
        {
            e.Handled = true;
            return;
        }

        ViewerKeys.Route(
            e,
            _editor.IsOpen,
            _markup.IsActive,
            _crop.IsActive,
            _rename.IsOpen,
            Outline.IsKeyboardFocusWithin,
            Outline.SelectedItem as PdfBookmark,
            () => _editor.Commit(),
            () =>
            {
                CloseTextEditor();
                ApplyMarkup();
            },
            CancelMarkup,
            () =>
            {
                var confirmed = _crop.TryPrepareConfirm(out var rect, out var endedDrag);
                if (endedDrag)
                {
                    _crop.Apply(CropLayer, _primary.Zoom);
                }

                ReleasePointerCapture(endedDrag);
                if (confirmed)
                {
                    var pdf = CreateCroppedPdf(rect);
                    _crop.Finish();
                    _crop.Apply(CropLayer, _primary.Zoom);
                    CropConfirmed?.Invoke(this, rect);
                    CropCompleted?.Invoke(this, pdf);
                }
            },
            () =>
            {
                _markup.ClearSelection();
                var ended = _crop.Cancel();
                _crop.Apply(CropLayer, _primary.Zoom);
                ReleasePointerCapture(ended);
                ApplyMarkup();
            },
            () => _rename.Commit(),
            () => _rename.Close(),
            bookmark => _rename.Begin(Outline, bookmark, CanEditBookmarks()),
            DeleteBookmark,
            () =>
            {
                _markup.ClearSelection();
                ApplyMarkup();
            },
            () =>
            {
                if (_markup.DeleteSelected())
                {
                    ApplyMarkup();
                }
            });
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var pane = PaneFrom(sender);
        ActivatePane(pane);
        if (_disposed || PageCount == 0 || e.Delta == 0 || pane.Page < 1)
        {
            return;
        }

        _currentTool.OnWheel(pane, e);
        e.Handled = true;
    }

    private void WheelZoom(PagePane pane, MouseWheelEventArgs e)
    {
        ZoomAt(pane, e.Delta > 0 ? WheelFactor : 1d / WheelFactor, e);
    }

    private void OnPanStart(object sender, MouseButtonEventArgs e)
    {
        var pane = PaneFrom(sender);
        ActivatePane(pane);
        if (_disposed || PageCount == 0 || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (_editor.ContainsSource(e.OriginalSource))
        {
            return;
        }

        if (_editor.IsOpen)
        {
            _editor.Commit();
        }

        _pointer.Down(pane, e);
        TrackHighlightCursor(pane, e);
    }

    private void OnPanMove(object sender, MouseEventArgs e)
    {
        var pane = PaneFrom(sender);
        _pointer.Move(pane, e);
        TrackHighlightCursor(pane, e);
    }

    private void OnPanEnd(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var pane = PaneFrom(sender);
        _pointer.Up(pane, e);
        TrackHighlightCursor(pane, e);
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var pane = PaneFrom(sender);
        _pointer.Lost(pane);
        TrackHighlightCursor(pane, e);
    }

    private IReadOnlyList<Rect> HighlightGlyphs()
    {
        if (_markup.Tool != MarkupToolKind.Highlight || PageCount < 1)
        {
            return Array.Empty<Rect>();
        }

        return PageCharacters(_primary.Page);
    }

    private IReadOnlyList<Rect> PageCharacters(int page)
    {
        if (page == _characterPage)
        {
            return _characters;
        }

        var chars = PageText.Chars(_renderer.CopyDocument(), page, PageCount);
        var bounds = new Rect[chars.Count];
        for (var index = 0; index < chars.Count; index++)
        {
            bounds[index] = chars[index].Bounds;
        }

        _characterPage = page;
        _characters = bounds;
        return bounds;
    }

    private void CancelMarkup()
    {
        _markup.ClearSelection();
        var ended = _markup.Cancel();
        ApplyMarkup();
        ReleasePointerCapture(ended);
    }

    private void ApplyMarkup()
    {
        SyncUnderlay(_primary);
        _markupSlot.Apply(_primary.Scale.PageSize, _primary.Zoom);
        _markup.Apply(MarkupLayer, HighlightLayer, _primary.Page, _primary.Zoom, HighlightGlyphs());
        _markup.CopyEditorStyle(out var fontSize, out var color, out var style);
        _editor.Apply(fontSize, color, style);
        PublishProperties();
        PublishTool();
        TakeKeyboard();
    }

    private void TakeKeyboard()
    {
        if (_disposed || !_markup.ClaimKeyboard() || _editor.IsOpen)
        {
            return;
        }

        Focus();
    }

    private void PublishTool()
    {
        MarkupTool.Publish(_markup.Tool, _markup.HasMarkupSelection);
        ApplyPointers();
    }

    private void PublishProperties()
    {
        _markup.CopyArrow(out var ends, out var head, out var headSize);
        _markup.CopyCloud(out var shape);
        _markup.CopyText(out var fontSize, out var style);
        if (_markup.Selected.Count == 0 && _markup.SelectedCallouts.Count > 0 && _markup.SelectedClouds.Count == 0)
        {
            var callout = _markup.SelectedCallouts[0];
            MarkupProperties.Push(
                callout.Color,
                callout.Thickness,
                callout.Opacity,
                _markup.ShowsArrow,
                callout.Ends,
                callout.Head,
                callout.HeadSize,
                _markup.ShowsText,
                fontSize,
                style,
                _markup.ShowsCloud,
                shape,
                _markup.ShowsStroke);
            return;
        }

        if (_markup.Selected.Count == 0 && _markup.SelectedClouds.Count > 0)
        {
            var cloud = _markup.SelectedClouds[0];
            MarkupProperties.Push(
                cloud.Color,
                cloud.Thickness,
                cloud.Opacity,
                _markup.ShowsArrow,
                ends,
                head,
                headSize,
                _markup.ShowsText,
                fontSize,
                style,
                _markup.ShowsCloud,
                cloud.Shape,
                _markup.ShowsStroke);
            return;
        }

        if (_markup.Selected.Count == 0 && _markup.SelectedText.Count > 0)
        {
            var text = _markup.SelectedText[0];
            MarkupProperties.Push(
                text.Color,
                _markup.Thickness,
                _markup.Opacity,
                _markup.ShowsArrow,
                ends,
                head,
                headSize,
                _markup.ShowsText,
                fontSize,
                style,
                _markup.ShowsCloud,
                shape,
                _markup.ShowsStroke);
            return;
        }

        if (_markup.Selected.Count == 0)
        {
            MarkupProperties.Push(
                _markup.Color,
                _markup.Thickness,
                _markup.Opacity,
                _markup.ShowsArrow,
                ends,
                head,
                headSize,
                _markup.ShowsText,
                fontSize,
                style,
                _markup.ShowsCloud,
                shape,
                _markup.ShowsStroke);
            return;
        }

        var first = _markup.Selected[0];
        MarkupProperties.Push(
            first.Color,
            first.Thickness,
            first.Opacity,
            _markup.ShowsArrow,
            ends,
            head,
            headSize,
            _markup.ShowsText,
            fontSize,
            style,
            _markup.ShowsCloud,
            shape,
            _markup.ShowsStroke);
    }

    private void OnSurfaceColor(Color color)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasMarkupSelection;
        _markup.ApplyColor(color);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceThickness(double thickness)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasMarkupSelection;
        _markup.ApplyThickness(thickness);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceOpacity(double opacity)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasMarkupSelection;
        _markup.ApplyOpacity(opacity);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceEnds(ArrowEnds ends)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedArrow() && !_markup.HasSelectedCallout();
        _markup.ApplyEnds(ends);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceHead(ArrowHead head)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedArrow() && !_markup.HasSelectedCallout();
        _markup.ApplyHead(head);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceHeadSize(double headSize)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedArrow() && !_markup.HasSelectedCallout();
        _markup.ApplyHeadSize(headSize);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceFontSize(double fontSize)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedCallout() && !_markup.HasSelectedText();
        _markup.ApplyFontSize(fontSize);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceStyle(TextStyle style)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedText() && !_markup.HasSelectedCallout();
        _markup.ApplyStyle(style);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void OnSurfaceShape(CloudShape shape)
    {
        if (_disposed)
        {
            return;
        }

        var defaults = !_markup.HasSelectedCloud();
        _markup.ApplyShape(shape);
        ApplyMarkup();
        if (defaults)
        {
            SaveChangedDefaults();
        }
    }

    private void SaveChangedDefaults()
    {
        if (_markupDefaults is null)
        {
            return;
        }

        _pendingDefaults = CurrentDefaults();
        if (_writingDefaults)
        {
            return;
        }

        _writingDefaults = true;
        var write = WriteDefaults();
        write.ContinueWith(
            completed =>
            {
                var exception = completed.Exception?.GetBaseException();
                if (exception is null)
                {
                    return;
                }

                Dispatcher.BeginInvoke(() => ExceptionDispatchInfo.Capture(exception).Throw());
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    private async Task WriteDefaults()
    {
        try
        {
            while (true)
            {
                if (_markupDefaults is not UIPersistence store || _pendingDefaults is not MarkupDefaultValues values)
                {
                    return;
                }

                _pendingDefaults = null;
                try
                {
                    await MarkupDefaults.SaveAsync(store, values).ConfigureAwait(true);
                }
                catch (Exception ex) when (Common.Core.PersistenceFault.Is(ex))
                {
                    PersistenceFault?.Invoke(this, new Common.Core.PersistenceFault(ex));
                }
            }
        }
        finally
        {
            _writingDefaults = false;
        }
    }

    private void ClickPage(PagePane pane, Point viewPoint)
    {
        if (!ReferenceEquals(pane, _primary) || _disposed || _markup.IsActive)
        {
            return;
        }

        _markup.SelectAt(pane.Scale.ToPage(viewPoint), pane.Page, ExtendDown());
        ApplyMarkup();
    }

    private void ChooseBand(PagePane pane, Point origin, Rect band)
    {
        if (!ReferenceEquals(pane, _primary) || _disposed)
        {
            return;
        }

        if (band.IsEmpty)
        {
            _markup.SelectAt(origin, pane.Page, ExtendDown());
        }
        else
        {
            _markup.SelectIn(band, pane.Page, ExtendDown());
        }

        ApplyMarkup();
    }

    private void ApplyDefaults(MarkupDefaultValues values)
    {
        if (_disposed)
        {
            return;
        }

        _markup.SetDefaults(values);
        PublishProperties();
    }

    private MarkupDefaultValues CurrentDefaults()
    {
        return new MarkupDefaultValues(
            _markup.Color,
            _markup.Thickness,
            _markup.Opacity,
            _markup.Ends,
            _markup.Head,
            _markup.HeadSize,
            _markup.FontSize,
            _markup.Shape,
            _markup.Style);
    }

    private void CommitText(string text)
    {
        _markup.Commit(text);
        ApplyMarkup();
    }

    private void SchedulePlacement(TextMarkup placement)
    {
        var epoch = _markup.Epoch;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (_disposed || _markup.Epoch != epoch)
            {
                return;
            }

            OpenEditor(placement, string.Empty, false);
        });
    }

    private void OpenEditor(TextMarkup placement, string text, bool select)
    {
        _markup.CopyEditorStyle(out var fontSize, out var color, out var style);
        _editor.Open(_markupSlot, placement, text, select, fontSize, color, style);
        ApplyMarkup();
    }

    private void CloseTextEditor()
    {
        _editor.Close();
        _markup.Abandon();
    }

    private void ReleasePointerCapture(bool endedDrag)
    {
        if (endedDrag)
        {
            _primary.ReleaseCapture();
        }
    }

    private void ToggleScrolling()
    {
        if (_disposed || PageCount == 0)
        {
            return;
        }

        _active.ToggleContinuous();
        ApplyPointers();
    }

    private void UsePan()
    {
        SetTool(ReferenceEquals(_currentTool, _pan) ? _select : _pan);
    }

    private void Wire(PagePane pane, bool menu)
    {
        var viewport = pane.Viewport;
        EventHandler layout = (_, _) => OnPaneLayout(pane);
        if (menu)
        {
            _primaryLayout = layout;
        }
        else
        {
            _secondaryLayout = layout;
        }

        viewport.SizeChanged += OnViewportSizeChanged;
        viewport.ScrollChanged += OnViewportScroll;
        viewport.LayoutUpdated += layout;
        viewport.PreviewMouseWheel += OnWheel;
        viewport.PreviewMouseDown += OnViewportInput;
        viewport.GotKeyboardFocus += OnViewportFocus;
        viewport.PreviewMouseLeftButtonDown += OnPanStart;
        viewport.PreviewMouseMove += OnPanMove;
        viewport.PreviewMouseLeftButtonUp += OnPanEnd;
        viewport.LostMouseCapture += OnLostMouseCapture;
        if (menu)
        {
            viewport.ContextMenuOpening += OnPageMenu;
        }
    }

    private void Unwire(PagePane pane, bool menu)
    {
        var viewport = pane.Viewport;
        var layout = menu ? _primaryLayout : _secondaryLayout;
        viewport.SizeChanged -= OnViewportSizeChanged;
        viewport.ScrollChanged -= OnViewportScroll;
        if (layout is not null)
        {
            viewport.LayoutUpdated -= layout;
        }

        viewport.PreviewMouseWheel -= OnWheel;
        viewport.PreviewMouseDown -= OnViewportInput;
        viewport.GotKeyboardFocus -= OnViewportFocus;
        viewport.PreviewMouseLeftButtonDown -= OnPanStart;
        viewport.PreviewMouseMove -= OnPanMove;
        viewport.PreviewMouseLeftButtonUp -= OnPanEnd;
        viewport.LostMouseCapture -= OnLostMouseCapture;
        if (menu)
        {
            viewport.ContextMenuOpening -= OnPageMenu;
        }

        pane.ReleaseCapture();
    }

    private void OnViewportInput(object sender, MouseButtonEventArgs e)
    {
        ActivatePane(PaneFrom(sender));
    }

    private void OnViewportFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ActivatePane(PaneFrom(sender));
    }

    private void OnPrimaryTab(object sender, RoutedEventArgs e)
    {
        Activate(_primary);
    }

    private void OnSecondaryTab(object sender, RoutedEventArgs e)
    {
        Activate(_secondary);
    }

    private void Activate(PagePane pane)
    {
        ActivatePane(pane);
        pane.Viewport.Focus();
        SelectOutline(pane.Page);
    }

    private void SelectOutline(int page)
    {
        _bookmarkRefresh++;
        try
        {
            OutlineTree.Select(Outline, Bookmarks, page);
        }
        finally
        {
            _bookmarkRefresh--;
        }
    }

    private void PromoteSecondary()
    {
        _primary.CopyContinuousFrom(_secondary);
        _primary.Restore(
            new ViewState(_secondary.Page, _secondary.Zoom, _secondary.HorizontalOffset, _secondary.VerticalOffset),
            PageCount);
    }

    private void UpdateTabs()
    {
        UpdateTab(_primary);
        UpdateTab(_secondary);
    }

    private void UpdateTab(PagePane pane)
    {
        var tab = pane == _primary ? PrimaryTab : SecondaryTab;
        tab.Content = PageTitle(pane.Page);
    }

    private string PageTitle(int page)
    {
        if (page < 1)
        {
            return string.Empty;
        }

        var title = FindTitle(Bookmarks, page);
        return string.IsNullOrWhiteSpace(title) ? $"Page {page}" : title;
    }

    private static string? FindTitle(IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Page == page && !string.IsNullOrWhiteSpace(bookmark.Title))
            {
                return bookmark.Title;
            }

            var nested = FindTitle(bookmark.Children, page);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnPaneLayout(PagePane pane)
    {
        if (_disposed || !pane.PaintPending || pane.Viewport.ViewportWidth <= 0 || pane.Viewport.ViewportHeight <= 0)
        {
            return;
        }

        PaintAfterLayout(pane);
    }

    private PagePane PaneFrom(object? sender)
    {
        if (ReferenceEquals(sender, _secondary.Viewport))
        {
            return _secondary;
        }

        return _primary;
    }

    private void Split(SplitKind kind)
    {
        if (kind == _split)
        {
            return;
        }

        var entering = _split == SplitKind.None && kind != SplitKind.None;
        _split = kind;
        ViewSplit.ColumnDefinitions.Clear();
        ViewSplit.RowDefinitions.Clear();
        Grid.SetRow(PrimaryPane, 0);
        Grid.SetColumn(PrimaryPane, 0);
        Grid.SetRowSpan(PrimaryPane, 1);
        Grid.SetColumnSpan(PrimaryPane, 1);
        Grid.SetRow(SplitBar, 0);
        Grid.SetColumn(SplitBar, 0);
        Grid.SetRowSpan(SplitBar, 1);
        Grid.SetColumnSpan(SplitBar, 1);
        Grid.SetRow(SecondaryPane, 0);
        Grid.SetColumn(SecondaryPane, 0);
        Grid.SetRowSpan(SecondaryPane, 1);
        Grid.SetColumnSpan(SecondaryPane, 1);
        if (kind == SplitKind.None)
        {
            SecondaryPane.Visibility = Visibility.Collapsed;
            SecondaryViewport.Visibility = Visibility.Collapsed;
            SplitBar.Visibility = Visibility.Collapsed;
            ShowTabClose(false);
            ActivatePane(_primary);
            SelectOutline(_primary.Page);
            return;
        }

        SecondaryPane.Visibility = Visibility.Visible;
        SecondaryViewport.Visibility = Visibility.Visible;
        SplitBar.Visibility = Visibility.Visible;
        ShowTabClose(true);
        SplitBar.ResizeBehavior = GridResizeBehavior.PreviousAndNext;
        if (kind == SplitKind.Vertical)
        {
            ViewSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ViewSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ViewSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(SplitBar, 1);
            Grid.SetColumn(SecondaryPane, 2);
            SplitBar.ResizeDirection = GridResizeDirection.Columns;
            SplitBar.HorizontalAlignment = HorizontalAlignment.Center;
            SplitBar.VerticalAlignment = VerticalAlignment.Stretch;
            SplitBar.Width = SplitterWidth;
            SplitBar.Height = double.NaN;
        }
        else
        {
            ViewSplit.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            ViewSplit.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ViewSplit.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(SplitBar, 1);
            Grid.SetRow(SecondaryPane, 2);
            SplitBar.ResizeDirection = GridResizeDirection.Rows;
            SplitBar.HorizontalAlignment = HorizontalAlignment.Stretch;
            SplitBar.VerticalAlignment = VerticalAlignment.Center;
            SplitBar.Height = SplitterWidth;
            SplitBar.Width = double.NaN;
        }

        UpdateLayout();
        if (entering)
        {
            CopyPrimaryToSecondary();
        }
    }

    private void ShowTabClose(bool split)
    {
        var visibility = split ? Visibility.Visible : Visibility.Collapsed;
        PrimaryClose.Visibility = visibility;
        SecondaryClose.Visibility = visibility;
    }

    private void CopyPrimaryToSecondary()
    {
        _secondary.History.Clear();
        _secondary.DisableContinuous();
        _secondary.SetZoom(_primary.Zoom);
        _secondary.Ready.Reset();
        _secondary.Detail.Cancel();
        _secondary.Scale.Cancel();
        _secondary.Offsets.Queue(_primary.HorizontalOffset, _primary.VerticalOffset, true, false);
        ShowPage(_secondary, _primary.Page);
    }

    private void FitPage(PagePane pane)
    {
        if (_disposed || PageCount == 0 || pane.Page < 1 || pane.Viewport.ViewportWidth <= 0 || pane.Viewport.ViewportHeight <= 0)
        {
            return;
        }

        var pageSize = pane.Scale.PageSize;
        if (pageSize.Width <= 0 || pageSize.Height <= 0)
        {
            var dips = _renderer.PageDipSize(pane.Page);
            pageSize = new Size(dips.Width, dips.Height);
        }

        if (pageSize.Width <= 0 || pageSize.Height <= 0)
        {
            return;
        }

        var fit = Math.Min(pane.Viewport.ViewportWidth / pageSize.Width, pane.Viewport.ViewportHeight / pageSize.Height);
        SetZoom(pane, Math.Clamp(fit, MinZoom, MaxZoom));
    }

    private void GoToPage(PagePane pane, int page)
    {
        if (_disposed || page < 1 || page > PageCount || page == pane.Page)
        {
            return;
        }

        pane.History.Remember(pane.View);
        ShowPage(pane, page);
    }

    private void Travel(PagePane pane, bool back)
    {
        if (_disposed)
        {
            return;
        }

        pane.Travel(back, PageCount);
    }

    private void SetZoom(PagePane pane, double zoom)
    {
        if (double.IsNaN(zoom))
        {
            return;
        }

        ChangeZoom(pane, Math.Clamp(zoom, MinZoom, MaxZoom));
    }

    private void ChangeZoom(PagePane pane, double zoom)
    {
        if (pane.Zoom == zoom)
        {
            return;
        }

        if (pane.Page >= 1)
        {
            pane.History.Remember(pane.View);
        }

        pane.SetZoom(zoom);
        if (pane.Page < 1)
        {
            return;
        }

        ApplyZoom(pane);
    }

    private void ApplyZoom(PagePane pane)
    {
        pane.Scale.Apply(pane.PageImage, pane.Zoom);
        SyncUnderlay(pane);
        _select.SetZoom(pane, pane.Zoom);
        _text.SetZoom(pane, pane.Zoom);
        if (pane == _primary)
        {
            ApplyMarkup();
            _crop.Apply(CropLayer, pane.Zoom);
        }

        ScheduleSharpen(pane);
    }

    private void ScheduleSharpen(PagePane pane)
    {
        if (_disposed || pane.Page < 1)
        {
            return;
        }

        pane.Ready.Arm(
            pane.Page,
            pane.Zoom,
            pane.PaintPending,
            pane.Scale,
            pane.Detail,
            new Size(pane.Viewport.ViewportWidth, pane.Viewport.ViewportHeight),
            pane.ScrollPosition,
            (shown, viewZoom) => Sharpen(pane, shown, viewZoom));
    }

    private void OnViewportScroll(object sender, ScrollChangedEventArgs e)
    {
        if (_disposed || (e.HorizontalChange == 0 && e.VerticalChange == 0))
        {
            return;
        }

        ScheduleSharpen(PaneFrom(sender));
    }

    private void ZoomAt(PagePane pane, double factor, MouseEventArgs e)
    {
        var pageX = 0d;
        var pageY = 0d;
        if (pane.Scale.PageSize.Width > 0 && pane.Scale.PageSize.Height > 0)
        {
            var pagePoint = e.GetPosition(pane.PageImage);
            pageX = pagePoint.X / pane.Scale.PageSize.Width;
            pageY = pagePoint.Y / pane.Scale.PageSize.Height;
        }

        var viewportPoint = e.GetPosition(pane.Viewport);
        var next = Math.Clamp(pane.Zoom * factor, MinZoom, MaxZoom);
        var changed = next != pane.Zoom;
        SetZoom(pane, next);
        if (changed)
        {
            pane.Viewport.UpdateLayout();
            var display = pane.Scale.DisplaySize;
            pane.ScrollTo((pageX * display.Width) - viewportPoint.X, (pageY * display.Height) - viewportPoint.Y);
        }
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            _ctrl = false;
            ApplyPointers();
            return;
        }

        if (e.Key is Key.LeftShift or Key.RightShift)
        {
            _shift = false;
        }
    }

    private void ActivatePane(PagePane pane)
    {
        var changed = !ReferenceEquals(_active, pane);
        _active = pane;
        ApplyPointers();
        if (changed)
        {
            PublishPageNumber();
        }
    }

    private void SetTool(IPointerTool tool)
    {
        if (ReferenceEquals(_currentTool, tool))
        {
            ApplyPointers();
            return;
        }

        _currentTool.OnDeactivated();
        _currentTool = tool;
        ApplyPointers();
    }

    private void ApplyPointers()
    {
        ApplyPointer(_primary);
        ApplyPointer(_secondary);
    }

    private void ApplyPointer(PagePane pane)
    {
        if (ReferenceEquals(pane, _primary) && _markup.Tool == MarkupToolKind.Highlight)
        {
            if (_markup.IsHighlightDragging && !_markup.IsHighlightCreationDrag)
            {
                pane.Viewport.Cursor = MarkupTools.Cursor(MarkupToolKind.Highlight);
                return;
            }

            if (_highlightCursor is Cursor highlight)
            {
                pane.Viewport.Cursor = highlight;
                return;
            }
        }

        pane.Viewport.Cursor = MarkupTools.Cursor(_markup.Tool) ?? _currentTool.CursorFor(pane);
    }

    private void TrackHighlightCursor(PagePane pane, MouseEventArgs e)
    {
        if (!ReferenceEquals(pane, _primary) || _markup.Tool != MarkupToolKind.Highlight || PageCount < 1)
        {
            return;
        }

        if (!_primary.Scale.TryToPage(PageImage, e.GetPosition(PageImage), _primary.Zoom, out var pagePoint))
        {
            return;
        }

        var glyphs = PageCharacters(_primary.Page);
        if (_markup.IsHighlightDragging)
        {
            if (_markup.TryCreationHighlightDrag(pagePoint, glyphs, out var freeLine))
            {
                _highlightFreeDrag ??= freeLine;
                UseHighlightCursor(HighlightCursor.Drag(_highlightFreeDrag.Value));
            }

            return;
        }

        _highlightFreeDrag = null;
        UseHighlightCursor(HighlightCursor.Choose(HighlightSnap.Near(glyphs, pagePoint)));
    }

    private void UseHighlightCursor(Cursor cursor)
    {
        _highlightCursor = cursor;
        Viewport.Cursor = cursor;
    }

    private void SyncUnderlay(PagePane pane)
    {
        var slot = ReferenceEquals(pane, _primary) ? _highlightSlot : _secondaryPlate;
        slot.Apply(pane.Scale.PageSize, pane.Zoom);
    }

    private bool ControlDown()
    {
        return _ctrl || (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
    }

    private bool ShiftDown()
    {
        return _shift || (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
    }

    private bool ExtendDown()
    {
        return ControlDown() || ShiftDown();
    }

    private static void OnPageNumberChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((PdfViewerControl)sender).ApplyPageNumber(e.NewValue as string);
    }

    private void ApplyPageNumber(string? text)
    {
        if (_pageNumberEdit || _disposed || _active is null)
        {
            return;
        }

        if (!TryReadPage(text, out var page, out var commit) || !commit)
        {
            return;
        }

        if (page == _active.Page)
        {
            PublishPageNumber();
            return;
        }

        GoToPage(_active, page);
    }

    private void CommitPageNumber()
    {
        if (_active is null)
        {
            return;
        }

        if (!TryReadPage(PageNumber, out var page, out _) || page == _active.Page)
        {
            PublishPageNumber();
            return;
        }

        GoToPage(_active, page);
    }

    private void PublishPageNumber()
    {
        if (_active is null)
        {
            return;
        }

        var text = FormatPageNumber(_active.Page, PageCount);
        if (PageNumber == text)
        {
            return;
        }

        _pageNumberEdit = true;
        try
        {
            SetCurrentValue(PageNumberProperty, text);
        }
        finally
        {
            _pageNumberEdit = false;
        }
    }

    private bool TryReadPage(string? text, out int page, out bool commit)
    {
        page = 0;
        commit = false;
        if (string.IsNullOrWhiteSpace(text) || PageCount < 1)
        {
            return false;
        }

        var index = 0;
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        var start = index;
        while (index < text.Length && char.IsDigit(text[index]))
        {
            index++;
        }

        if (start == index || !int.TryParse(text.AsSpan(start, index - start), NumberStyles.None, CultureInfo.InvariantCulture, out page))
        {
            return false;
        }

        if (page < 1 || page > PageCount)
        {
            return false;
        }

        commit = index < text.Length || page > PageCount / 10;
        return true;
    }

    private static string FormatPageNumber(int page, int count)
    {
        if (page < 1 || count < 1)
        {
            return string.Empty;
        }

        return $"{page} ({page} of {count})";
    }

}
