using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PDFiumCore;

namespace PdfViewer;

public sealed partial class PdfViewerControl : UserControl, IDisposable
{
    private const double MinZoom = 0.25;
    private const double MaxZoom = 4;
    private const double WheelFactor = 1.1;
    private const double ScrollStep = 48;

    private enum PointerTool
    {
        Pan,
        Select,
        SelectText,
        Zoom,
    }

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

    private static readonly List<MemoryStream> CursorStreams = [];

    internal static Cursor ZoomInCursor { get; } = CreateZoomCursor(true);

    internal static Cursor ZoomOutCursor { get; } = CreateZoomCursor(false);

    private readonly PdfPageRenderer _renderer = new();
    private readonly PagePane _primary;
    private readonly PagePane _secondary;
    private readonly CropMode _crop = new();
    private readonly MarkupMode _markup = new();
    private readonly TextMarkupEditor _editor;
    private readonly OutlineDrag _drag = new();
    private readonly OutlineRename _rename;
    private readonly OutlineMenus _menus;

    private PagePane _active;
    private EventHandler? _primaryLayout;
    private EventHandler? _secondaryLayout;
    private readonly PointerOverlay _primaryOverlay = new();
    private readonly PointerOverlay _secondaryOverlay = new();
    private readonly List<PageChar> _chars = [];

    private PointerTool _tool = PointerTool.Pan;
    private SplitKind _split = SplitKind.None;
    private int _bookmarkRefresh;
    private bool _disposed;
    private bool _ctrl;
    private bool _pageNumberEdit;
    private bool _banding;
    private bool _textDrag;
    private string? _sourcePath;
    private string _selectedText = string.Empty;
    private PagePane? _bandPane;
    private PagePane? _textPane;
    private Point _bandOrigin;
    private Point _textOrigin;

    public PdfViewerControl()
    {
        InitializeComponent();
        _primary = new PagePane(Viewport, PageImage, Dispatcher);
        _secondary = new PagePane(SecondaryViewport, SecondaryPageImage, Dispatcher);
        _active = _primary;
        _rename = new OutlineRename((bookmark, title) => RenameBookmark(bookmark, title));
        _menus = new OutlineMenus(
            CanEditBookmarks,
            parent => AddBookmark(parent, PdfBookmark.DefaultTitle, CurrentPage),
            bookmark => _rename.Begin(Outline, bookmark, CanEditBookmarks()),
            DeleteBookmark);
        MarkupLayer = new MarkupOverlay();
        PageHost.Children.Add(MarkupLayer);
        CropLayer = new CropOverlay();
        PageHost.Children.Add(CropLayer);
        PageHost.Children.Add(_primaryOverlay);
        ((Panel)SecondaryPageImage.Parent).Children.Add(_secondaryOverlay);
        _editor = new TextMarkupEditor(CommitText);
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
    }

    internal int SecondaryPage => _secondary.Page;

    internal Rect SelectionBand => _primaryOverlay.Band;

    internal int TextHighlightCount => _primaryOverlay.HighlightCount;

    internal MarkupOverlay MarkupLayer { get; }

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

            if (_primary.Page == value)
            {
                return;
            }

            _primary.Remember(_primary.Capture());
            CloseTextEditor();
            if (_crop.IsActive)
            {
                ReleasePointerCapture(_crop.ClearRectangle());
            }

            ReleasePointerCapture(_markup.CancelDraft());
            ShowPage(_primary, value);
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

            if (_primary.Zoom == value)
            {
                return;
            }

            if (_primary.Page >= 1)
            {
                _primary.Remember(_primary.Capture());
            }

            _primary.Zoom = value;
            if (_primary.Page < 1)
            {
                return;
            }

            ApplyZoom(_primary);
        }
    }

    // Page space: top-left of the current page, Y down, DIPs at zoom 1.
    public event EventHandler<Rect>? CropConfirmed;

    public event EventHandler<byte[]>? CropCompleted;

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
        }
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

    public void BeginLine()
    {
        BeginMarkup(() => _markup.Begin(MarkupKind.Line));
    }

    public void BeginRectangle()
    {
        BeginMarkup(() => _markup.Begin(MarkupKind.Rectangle));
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
        _sourcePath = path;
        ApplySplit(SplitKind.None);
        _primary.ClearHistory();
        _secondary.ClearHistory();
        _secondary.Continuous = false;
        _secondary.Page = 0;
        _secondary.Zoom = 1;
        _secondary.PaintPending = false;
        _secondary.HasPendingOffset = false;
        _secondary.Ready.Reset();
        _secondary.Detail.Cancel();
        _secondary.Scale.Cancel();
        _secondary.Scale.Clear(SecondaryPageImage);
        _primary.Zoom = 1;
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
        _primary.Panning = false;
        _secondary.Panning = false;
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
            var pending = pane.HasPendingOffset;
            var horizontal = pane.Viewport.HorizontalOffset;
            var vertical = pane.Viewport.VerticalOffset;
            pane.Scale.Apply(pane.PageImage, pane.Zoom);
            ShowPage(pane, pane.Page);
            if (pending)
            {
                return;
            }

            pane.Viewport.ScrollToHorizontalOffset(horizontal);
            pane.Viewport.ScrollToVerticalOffset(vertical);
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
            pane.Page = page;
            if (pageChanged && ReferenceEquals(pane, _textPane))
            {
                ClearTextHighlight();
            }

            UpdateTab(pane);
            if (ReferenceEquals(pane, _active))
            {
                PublishPageNumber();
            }

            if (pane == _primary)
            {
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
                () =>
                {
                    if (pane == _primary)
                    {
                        ApplyMarkup();
                        _crop.Apply(CropLayer, pane.Zoom);
                    }
                },
                (shown, viewZoom) => Sharpen(pane, shown, viewZoom)))
            {
                ApplyPendingOffset(pane);
                return;
            }

            if (page < 1)
            {
                pane.PaintPending = false;
                pane.HasPendingOffset = false;
                pane.Ready.ClearBase();
                pane.Detail.Cancel();
                pane.Scale.Clear(pane.PageImage);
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
                pane.Ready.Arm(
                    pane.Page,
                    pane.Zoom,
                    pane.PaintPending,
                    pane.Scale,
                    pane.Detail,
                    (shown, viewZoom) => Sharpen(pane, shown, viewZoom));
                ApplyPendingOffset(pane);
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
            new Point(pane.Viewport.HorizontalOffset, pane.Viewport.VerticalOffset),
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

        if (e.Key == Key.Enter && PageNumberBox.IsKeyboardFocusWithin)
        {
            CommitPageNumber();
            e.Handled = true;
            return;
        }

        if (IsCopy(e))
        {
            Clipboard.SetText(_selectedText);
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
            () =>
            {
                var ended = _markup.Cancel();
                ApplyMarkup();
                ReleasePointerCapture(ended);
            },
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
                var ended = _crop.Cancel();
                _crop.Apply(CropLayer, _primary.Zoom);
                ReleasePointerCapture(ended);
            },
            () => _rename.Commit(),
            () => _rename.Close(),
            bookmark => _rename.Begin(Outline, bookmark, CanEditBookmarks()),
            DeleteBookmark);
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var pane = PaneFrom(sender);
        ActivatePane(pane);
        if (_disposed || PageCount == 0 || e.Delta == 0 || pane.Page < 1)
        {
            return;
        }

        if (pane.Continuous)
        {
            ScrollPages(pane, e.Delta);
        }
        else
        {
            ZoomAt(pane, e.Delta > 0 ? WheelFactor : 1d / WheelFactor, e);
        }

        e.Handled = true;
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

        if (pane == _primary && _markup.IsActive && TryGetPagePoint(e, out var markupPoint))
        {
            if (_markup.TryEdit(markupPoint, _primary.Page, out var existing))
            {
                OpenEditor(existing, existing.Text, true);
                e.Handled = true;
                return;
            }

            _markup.Press(markupPoint, _primary.Scale.PageSize);
            ApplyMarkup();
            Viewport.CaptureMouse();
            e.Handled = true;
            return;
        }

        if (pane == _primary && _crop.IsActive && TryGetPagePoint(e, out var pagePoint))
        {
            _crop.Press(pagePoint, _primary.Scale.PageSize, OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / _primary.Zoom);
            _crop.Apply(CropLayer, _primary.Zoom);
            Viewport.CaptureMouse();
            e.Handled = true;
            return;
        }

        if (_tool == PointerTool.Zoom)
        {
            ZoomAt(pane, ZoomOutActive ? 1d / WheelFactor : WheelFactor, e);
            e.Handled = true;
            return;
        }

        if (_tool == PointerTool.Select)
        {
            BeginBand(pane, e.GetPosition(pane.PageImage));
            e.Handled = true;
            return;
        }

        if (_tool == PointerTool.SelectText)
        {
            BeginTextSelection(pane, e.GetPosition(pane.PageImage));
            e.Handled = true;
            return;
        }

        if (_tool != PointerTool.Pan)
        {
            return;
        }

        pane.Panning = true;
        pane.PanOrigin = e.GetPosition(pane.Viewport);
        pane.PanStartHorizontal = pane.Viewport.HorizontalOffset;
        pane.PanStartVertical = pane.Viewport.VerticalOffset;
        pane.Viewport.CaptureMouse();
        e.Handled = true;
    }

    private void OnPanMove(object sender, MouseEventArgs e)
    {
        var pane = PaneFrom(sender);
        if (pane == _primary)
        {
            var pagePoint = _primary.Scale.ToPage(e.GetPosition(PageImage));
            if (_markup.Move(pagePoint, _primary.Scale.PageSize))
            {
                ApplyMarkup();
                e.Handled = true;
                return;
            }

            if (_crop.Move(pagePoint, _primary.Scale.PageSize))
            {
                _crop.Apply(CropLayer, _primary.Zoom);
                e.Handled = true;
                return;
            }
        }

        if (_banding && ReferenceEquals(pane, _bandPane))
        {
            Overlay(pane).ShowBand(new Rect(_bandOrigin, e.GetPosition(pane.PageImage)), pane.Zoom);
            e.Handled = true;
            return;
        }

        if (_textDrag && ReferenceEquals(pane, _textPane))
        {
            SelectText(pane, e.GetPosition(pane.PageImage));
            e.Handled = true;
            return;
        }

        if (!pane.Panning)
        {
            return;
        }

        var delta = e.GetPosition(pane.Viewport) - pane.PanOrigin;
        pane.Viewport.ScrollToHorizontalOffset(pane.PanStartHorizontal - delta.X);
        pane.Viewport.ScrollToVerticalOffset(pane.PanStartVertical - delta.Y);
        e.Handled = true;
    }

    private void OnPanEnd(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var pane = PaneFrom(sender);
        if (pane == _primary)
        {
            if (EndMarkupDrag())
            {
                e.Handled = true;
                return;
            }

            if (EndCropDrag())
            {
                e.Handled = true;
                return;
            }
        }

        if (EndBand(pane) || EndTextDrag(pane))
        {
            e.Handled = true;
            return;
        }

        if (!pane.Panning)
        {
            return;
        }

        EndPan(pane);
        e.Handled = true;
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var pane = PaneFrom(sender);
        EndPan(pane);
        EndBand(pane);
        EndTextDrag(pane);
        if (pane == _primary)
        {
            EndMarkupDrag();
            EndCropDrag();
        }
    }

    private void EndPan(PagePane pane)
    {
        if (!pane.Panning)
        {
            return;
        }

        var startHorizontal = pane.PanStartHorizontal;
        var startVertical = pane.PanStartVertical;
        pane.Panning = false;
        if (pane.Viewport.IsMouseCaptured)
        {
            pane.Viewport.ReleaseMouseCapture();
        }

        if (pane.Viewport.HorizontalOffset != startHorizontal || pane.Viewport.VerticalOffset != startVertical)
        {
            pane.Remember(new ViewSnapshot(pane.Page, pane.Zoom, startHorizontal, startVertical));
        }
    }

    private bool EndCropDrag()
    {
        if (!_crop.Release())
        {
            return false;
        }

        _crop.Apply(CropLayer, _primary.Zoom);
        ReleasePointerCapture(true);
        return true;
    }

    private bool EndMarkupDrag()
    {
        if (!_markup.Release(_primary.Page))
        {
            return false;
        }

        ApplyMarkup();
        ReleasePointerCapture(true);
        if (_markup.TakePlacement() is TextMarkup placement)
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

        return true;
    }

    private void ApplyMarkup()
    {
        _markup.Apply(MarkupLayer, _primary.Page, _primary.Zoom);
        _editor.Apply(_primary.Zoom, _markup.FontSize, _markup.Color);
    }

    private void CommitText(string text)
    {
        _markup.Commit(text);
        ApplyMarkup();
    }

    private void OpenEditor(TextMarkup placement, string text, bool select)
    {
        _editor.Open(PageHost, placement, text, select, _primary.Zoom, _markup.FontSize, _markup.Color);
        ApplyMarkup();
    }

    private void CloseTextEditor()
    {
        _editor.Close();
        _markup.Abandon();
    }

    private void ReleasePointerCapture(bool endedDrag)
    {
        if (endedDrag && Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }
    }

    private bool TryGetPagePoint(MouseEventArgs e, out Point pagePoint)
    {
        return _primary.Scale.TryToPage(PageImage, e.GetPosition(PageImage), _primary.Zoom, out pagePoint);
    }

    private void OnUnsplit(object sender, RoutedEventArgs e)
    {
        ApplySplit(SplitKind.None);
    }

    private void OnCloseTab(object sender, RoutedEventArgs e)
    {
        if (_split != SplitKind.None && ReferenceEquals(sender, PrimaryClose))
        {
            PromoteSecondary();
        }

        ApplySplit(SplitKind.None);
    }

    private void OnSplitVertical(object sender, RoutedEventArgs e)
    {
        ApplySplit(SplitKind.Vertical);
    }

    private void OnSplitHorizontal(object sender, RoutedEventArgs e)
    {
        ApplySplit(SplitKind.Horizontal);
    }

    private void OnOneFullPage(object sender, RoutedEventArgs e)
    {
        FitPage(_active);
    }

    private void OnScrollingPages(object sender, RoutedEventArgs e)
    {
        if (_disposed || PageCount == 0)
        {
            return;
        }

        _active.Continuous = !_active.Continuous;
        ApplyPointers();
    }

    private void OnPan(object sender, RoutedEventArgs e)
    {
        SetTool(_tool == PointerTool.Pan ? PointerTool.Select : PointerTool.Pan);
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
        SetTool(PointerTool.Select);
    }

    private void OnSelectText(object sender, RoutedEventArgs e)
    {
        SetTool(PointerTool.SelectText);
    }

    private void OnZoomTool(object sender, RoutedEventArgs e)
    {
        SetTool(PointerTool.Zoom);
    }

    private void OnFirstPage(object sender, RoutedEventArgs e)
    {
        GoToPage(_active, 1);
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
        GoToPage(_active, _active.Page - 1);
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
        GoToPage(_active, _active.Page + 1);
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
        GoToPage(_active, PageCount);
    }

    private void OnPreviousView(object sender, RoutedEventArgs e)
    {
        Travel(_active, true);
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
        Travel(_active, false);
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

        if (viewport.IsMouseCaptured)
        {
            viewport.ReleaseMouseCapture();
        }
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
        var page = _secondary.Page;
        var zoom = _secondary.Zoom;
        var horizontal = _secondary.Viewport.HorizontalOffset;
        var vertical = _secondary.Viewport.VerticalOffset;
        _primary.Continuous = _secondary.Continuous;
        _primary.SuppressHistory = true;
        try
        {
            if (page >= 1 && page <= PageCount && page != _primary.Page)
            {
                if (!double.IsNaN(zoom))
                {
                    _primary.Zoom = zoom;
                }

                _primary.HasPendingOffset = true;
                _primary.ApplyHorizontal = true;
                _primary.PendingVerticalFromBottom = false;
                _primary.PendingHorizontal = horizontal;
                _primary.PendingVertical = vertical;
                CurrentPage = page;
                return;
            }

            if (!double.IsNaN(zoom) && _primary.Zoom != zoom)
            {
                _primary.Zoom = zoom;
                ApplyZoom(_primary);
            }

            _primary.Viewport.UpdateLayout();
            _primary.Viewport.ScrollToHorizontalOffset(horizontal);
            _primary.Viewport.ScrollToVerticalOffset(vertical);
        }
        finally
        {
            _primary.SuppressHistory = false;
        }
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

    private void ApplySplit(SplitKind kind)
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
        _secondary.ClearHistory();
        _secondary.Continuous = false;
        _secondary.Zoom = _primary.Zoom;
        _secondary.Ready.Reset();
        _secondary.Detail.Cancel();
        _secondary.Scale.Cancel();
        _secondary.HasPendingOffset = true;
        _secondary.ApplyHorizontal = true;
        _secondary.PendingVerticalFromBottom = false;
        _secondary.PendingHorizontal = _primary.Viewport.HorizontalOffset;
        _secondary.PendingVertical = _primary.Viewport.VerticalOffset;
        ShowPage(_secondary, _primary.Page);
    }

    private void FitPage(PagePane pane)
    {
        if (_disposed || PageCount == 0 || pane.Page < 1 || pane.Viewport.ViewportWidth <= 0 || pane.Viewport.ViewportHeight <= 0)
        {
            return;
        }

        var dips = _renderer.PageDipSize(pane.Page);
        if (dips.Width <= 0 || dips.Height <= 0)
        {
            return;
        }

        var fit = Math.Min(pane.Viewport.ViewportWidth / dips.Width, pane.Viewport.ViewportHeight / dips.Height);
        SetZoom(pane, Math.Clamp(fit, MinZoom, MaxZoom));
    }

    private void GoToPage(PagePane pane, int page)
    {
        if (_disposed || page < 1 || page > PageCount || page == pane.Page)
        {
            return;
        }

        if (pane == _primary)
        {
            CurrentPage = page;
            return;
        }

        pane.Remember(pane.Capture());
        ShowPage(pane, page);
    }

    private void ScrollPages(PagePane pane, int delta)
    {
        var next = pane.Viewport.VerticalOffset + (delta > 0 ? -ScrollStep : ScrollStep);
        var limit = pane.Viewport.ScrollableHeight;
        if (next < 0)
        {
            if (pane.Page <= 1)
            {
                pane.Viewport.ScrollToVerticalOffset(0);
                return;
            }

            pane.HasPendingOffset = true;
            pane.ApplyHorizontal = false;
            pane.PendingVerticalFromBottom = true;
            pane.PendingVertical = -next;
            GoToPage(pane, pane.Page - 1);
            return;
        }

        if (next > limit)
        {
            if (pane.Page >= PageCount)
            {
                pane.Viewport.ScrollToVerticalOffset(limit);
                return;
            }

            pane.HasPendingOffset = true;
            pane.ApplyHorizontal = false;
            pane.PendingVerticalFromBottom = false;
            pane.PendingVertical = next - limit;
            GoToPage(pane, pane.Page + 1);
            return;
        }

        pane.Viewport.ScrollToVerticalOffset(next);
    }

    private void Travel(PagePane pane, bool back)
    {
        if (_disposed || pane.Page < 1)
        {
            return;
        }

        if (back)
        {
            if (!pane.TryBack(out var snapshot))
            {
                return;
            }

            var current = pane.Capture();
            Restore(pane, snapshot);
            pane.PushForward(current);
            return;
        }

        if (!pane.TryForward(out var forward))
        {
            return;
        }

        var present = pane.Capture();
        Restore(pane, forward);
        pane.PushBack(present);
    }

    private void Restore(PagePane pane, ViewSnapshot snapshot)
    {
        pane.SuppressHistory = true;
        try
        {
            var pageChanges = snapshot.Page != pane.Page && snapshot.Page >= 1 && snapshot.Page <= PageCount;
            if (pageChanges)
            {
                pane.HasPendingOffset = true;
                pane.ApplyHorizontal = true;
                pane.PendingVerticalFromBottom = false;
                pane.PendingHorizontal = snapshot.HorizontalOffset;
                pane.PendingVertical = snapshot.VerticalOffset;
                if (pane == _primary)
                {
                    CurrentPage = snapshot.Page;
                }
                else
                {
                    ShowPage(pane, snapshot.Page);
                }
            }

            if (snapshot.Zoom != pane.Zoom)
            {
                SetZoom(pane, snapshot.Zoom);
            }
        }
        finally
        {
            pane.SuppressHistory = false;
        }
    }

    private void SetZoom(PagePane pane, double zoom)
    {
        if (double.IsNaN(zoom))
        {
            return;
        }

        zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        if (pane == _primary)
        {
            Zoom = zoom;
            return;
        }

        if (pane.Zoom == zoom)
        {
            return;
        }

        if (pane.Page >= 1)
        {
            pane.Remember(pane.Capture());
        }

        pane.Zoom = zoom;
        if (pane.Page < 1)
        {
            return;
        }

        ApplyZoom(pane);
    }

    private void ApplyZoom(PagePane pane)
    {
        pane.Scale.Apply(pane.PageImage, pane.Zoom);
        Overlay(pane).SetZoom(pane.Zoom);
        if (pane == _primary)
        {
            ApplyMarkup();
            _crop.Apply(CropLayer, pane.Zoom);
        }

        pane.Ready.Arm(
            pane.Page,
            pane.Zoom,
            pane.PaintPending,
            pane.Scale,
            pane.Detail,
            (shown, viewZoom) => Sharpen(pane, shown, viewZoom));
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
            pane.Viewport.ScrollToHorizontalOffset((pageX * display.Width) - viewportPoint.X);
            pane.Viewport.ScrollToVerticalOffset((pageY * display.Height) - viewportPoint.Y);
        }
    }

    private void ApplyPendingOffset(PagePane pane)
    {
        if (!pane.HasPendingOffset || pane.Viewport.ViewportHeight <= 0)
        {
            return;
        }

        pane.Viewport.UpdateLayout();
        if (pane.ApplyHorizontal)
        {
            pane.Viewport.ScrollToHorizontalOffset(pane.PendingHorizontal);
        }

        var vertical = pane.PendingVerticalFromBottom
            ? Math.Max(0, pane.Viewport.ScrollableHeight - pane.PendingVertical)
            : pane.PendingVertical;
        pane.HasPendingOffset = false;
        pane.Viewport.ScrollToVerticalOffset(vertical);
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.LeftCtrl or Key.RightCtrl))
        {
            return;
        }

        _ctrl = false;
        ApplyPointers();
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

    private void SetTool(PointerTool tool)
    {
        var changed = _tool != tool;
        _tool = tool;
        if (changed)
        {
            ClearBand();
            ClearTextHighlight();
        }

        ApplyPointers();
    }

    private void ApplyPointers()
    {
        ApplyPointer(_primary);
        ApplyPointer(_secondary);
    }

    private void ApplyPointer(PagePane pane)
    {
        pane.Viewport.Cursor = CursorFor(pane);
    }

    private Cursor? CursorFor(PagePane pane)
    {
        if (ReferenceEquals(pane, _active))
        {
            if (_tool == PointerTool.Zoom)
            {
                return ZoomOutActive ? ZoomOutCursor : ZoomInCursor;
            }

            if (_tool == PointerTool.SelectText)
            {
                return Cursors.IBeam;
            }

            if (_tool == PointerTool.Pan)
            {
                return Cursors.Hand;
            }
        }

        return pane.Continuous ? Cursors.Hand : null;
    }

    private bool ZoomOutActive => _ctrl || (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

    private bool IsCopy(KeyEventArgs e)
    {
        if (e.Key != Key.C || _tool != PointerTool.SelectText || _editor.IsOpen || _selectedText.Length == 0)
        {
            return false;
        }

        return _ctrl || (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
    }

    private void BeginBand(PagePane pane, Point origin)
    {
        ClearBand();
        _bandPane = pane;
        _bandOrigin = origin;
        _banding = true;
        Overlay(pane).ShowBand(new Rect(origin, origin), pane.Zoom);
        pane.Viewport.CaptureMouse();
    }

    private bool EndBand(PagePane pane)
    {
        if (!_banding || !ReferenceEquals(pane, _bandPane))
        {
            return false;
        }

        _banding = false;
        ReleasePaneCapture(pane);
        return true;
    }

    private void ClearBand()
    {
        var pane = _bandPane;
        _banding = false;
        _bandPane = null;
        _primaryOverlay.HideBand();
        _secondaryOverlay.HideBand();
        ReleasePaneCapture(pane);
    }

    private void BeginTextSelection(PagePane pane, Point origin)
    {
        ClearTextHighlight();
        _textPane = pane;
        _textOrigin = origin;
        _textDrag = true;
        _chars.AddRange(LoadChars(pane.Page));
        SelectText(pane, origin);
        pane.Viewport.CaptureMouse();
    }

    private void SelectText(PagePane pane, Point point)
    {
        var drag = new Rect(_textOrigin, point);
        var hits = new List<Rect>();
        var text = new StringBuilder();
        foreach (var character in _chars)
        {
            if (!character.Bounds.IntersectsWith(drag))
            {
                continue;
            }

            hits.Add(character.Bounds);
            text.Append(character.Value);
        }

        _selectedText = text.ToString();
        Overlay(pane).ShowHighlights(hits, pane.Zoom);
    }

    private bool EndTextDrag(PagePane pane)
    {
        if (!_textDrag || !ReferenceEquals(pane, _textPane))
        {
            return false;
        }

        _textDrag = false;
        ReleasePaneCapture(pane);
        return true;
    }

    private void ClearTextHighlight()
    {
        var pane = _textPane;
        var release = _textDrag;
        _textDrag = false;
        _textPane = null;
        _selectedText = string.Empty;
        _chars.Clear();
        _primaryOverlay.ClearHighlights();
        _secondaryOverlay.ClearHighlights();
        if (release)
        {
            ReleasePaneCapture(pane);
        }
    }

    private List<PageChar> LoadChars(int page)
    {
        var chars = new List<PageChar>();
        if (page < 1 || PageCount < 1)
        {
            return chars;
        }

        using var document = PdfMemDocument.Open(_renderer.CopyDocument());
        var pdfPage = fpdfview.FPDF_LoadPage(document.Handle, page - 1);
        if (pdfPage is null)
        {
            return chars;
        }

        try
        {
            var height = fpdfview.FPDF_GetPageHeightF(pdfPage);
            var textPage = fpdf_text.FPDFTextLoadPage(pdfPage);
            if (textPage is null)
            {
                return chars;
            }

            try
            {
                var count = fpdf_text.FPDFTextCountChars(textPage);
                for (var index = 0; index < count; index++)
                {
                    double left = 0;
                    double right = 0;
                    double bottom = 0;
                    double top = 0;
                    if (fpdf_text.FPDFTextGetCharBox(textPage, index, ref left, ref right, ref bottom, ref top) == 0)
                    {
                        continue;
                    }

                    var unicode = fpdf_text.FPDFTextGetUnicode(textPage, index);
                    if (unicode == 0 || unicode > char.MaxValue)
                    {
                        continue;
                    }

                    var bounds = ToPageDip(left, right, bottom, top, height);
                    if (bounds.IsEmpty)
                    {
                        continue;
                    }

                    chars.Add(new PageChar(bounds, (char)unicode));
                }
            }
            finally
            {
                fpdf_text.FPDFTextClosePage(textPage);
            }
        }
        finally
        {
            fpdfview.FPDF_ClosePage(pdfPage);
        }

        return chars;
    }

    private static Rect ToPageDip(double left, double right, double bottom, double top, float pageHeight)
    {
        var x = PdfUnits.ToDips(Math.Min(left, right));
        var y = PdfUnits.ToDips(pageHeight - Math.Max(bottom, top));
        var width = PdfUnits.ToDips(Math.Abs(right - left));
        var height = PdfUnits.ToDips(Math.Abs(top - bottom));
        return new Rect(x, y, width, height);
    }

    private PointerOverlay Overlay(PagePane pane)
    {
        return ReferenceEquals(pane, _secondary) ? _secondaryOverlay : _primaryOverlay;
    }

    private static void ReleasePaneCapture(PagePane? pane)
    {
        if (pane?.Viewport.IsMouseCaptured == true)
        {
            pane.Viewport.ReleaseMouseCapture();
        }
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

    private static Cursor CreateZoomCursor(bool zoomIn)
    {
        const int size = 32;
        var pixels = new byte[size * size * 4];
        DrawMagnifier(pixels, size, zoomIn);
        var stream = new MemoryStream();
        WriteCursor(stream, pixels, size, 10, 10);
        stream.Position = 0;
        CursorStreams.Add(stream);
        return new Cursor(stream);
    }

    private static void DrawMagnifier(byte[] pixels, int size, bool zoomIn)
    {
        const int center = 10;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                var distance = Math.Sqrt((dx * dx) + (dy * dy));
                var onHandle = Math.Abs((x - 16) - (y - 16)) <= 1 && x is >= 15 and <= 28 && y is >= 15 and <= 28;
                byte blue = 0;
                byte green = 0;
                byte red = 0;
                byte alpha = 0;
                if (distance <= 8)
                {
                    alpha = 255;
                    var symbol = Math.Abs(dy) <= 1 && Math.Abs(dx) <= 3;
                    if (zoomIn)
                    {
                        symbol = symbol || (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 3);
                    }

                    if (distance < 6.2 && !symbol)
                    {
                        blue = 255;
                        green = 255;
                        red = 255;
                    }
                }
                else if (onHandle)
                {
                    alpha = 255;
                }

                var pixel = ((y * size) + x) * 4;
                pixels[pixel] = blue;
                pixels[pixel + 1] = green;
                pixels[pixel + 2] = red;
                pixels[pixel + 3] = alpha;
            }
        }
    }

    private static void WriteCursor(Stream stream, byte[] pixels, int size, int hotX, int hotY)
    {
        var writer = new BinaryWriter(stream);
        var andRow = ((size + 31) / 32) * 4;
        var xorSize = size * size * 4;
        var andSize = andRow * size;
        var imageSize = 40 + xorSize + andSize;
        writer.Write((ushort)0);
        writer.Write((ushort)2);
        writer.Write((ushort)1);
        writer.Write((byte)size);
        writer.Write((byte)size);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)hotX);
        writer.Write((ushort)hotY);
        writer.Write(imageSize);
        writer.Write(22);
        writer.Write(40);
        writer.Write(size);
        writer.Write(size * 2);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);
        writer.Write(xorSize + andSize);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        for (var y = size - 1; y >= 0; y--)
        {
            for (var x = 0; x < size; x++)
            {
                var pixel = ((y * size) + x) * 4;
                var alpha = pixels[pixel + 3];
                writer.Write((byte)(pixels[pixel] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 1] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 2] * alpha / 255));
                writer.Write(alpha);
            }
        }

        for (var y = size - 1; y >= 0; y--)
        {
            var row = new byte[andRow];
            for (var x = 0; x < size; x++)
            {
                if (pixels[(((y * size) + x) * 4) + 3] < 128)
                {
                    row[x / 8] |= (byte)(0x80 >> (x % 8));
                }
            }

            writer.Write(row);
        }

        writer.Flush();
    }

    private readonly record struct PageChar(Rect Bounds, char Value);

    private sealed class PointerOverlay : FrameworkElement
    {
        private static readonly Pen BandPen = CreateBandPen();
        private static readonly Brush HighlightFill = CreateHighlight();

        private readonly List<Rect> _highlights = [];
        private Rect _band;
        private bool _bandShown;
        private double _zoom = 1;

        public PointerOverlay()
        {
            IsHitTestVisible = false;
            SnapsToDevicePixels = true;
        }

        public Rect Band => _bandShown && _band.Width > 0 && _band.Height > 0 ? _band : Rect.Empty;

        public int HighlightCount => _highlights.Count;

        public void ShowBand(Rect pageRect, double zoom)
        {
            _band = pageRect;
            _bandShown = true;
            _zoom = zoom;
            InvalidateVisual();
        }

        public void HideBand()
        {
            _band = Rect.Empty;
            _bandShown = false;
            InvalidateVisual();
        }

        public void ShowHighlights(IReadOnlyList<Rect> pageRects, double zoom)
        {
            _highlights.Clear();
            _highlights.AddRange(pageRects);
            _zoom = zoom;
            InvalidateVisual();
        }

        public void ClearHighlights()
        {
            _highlights.Clear();
            InvalidateVisual();
        }

        public void SetZoom(double zoom)
        {
            _zoom = zoom;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var zoom = _zoom <= 0 ? 1 : _zoom;
            if (_bandShown)
            {
                drawingContext.DrawRectangle(null, BandPen, Scale(_band, zoom));
            }

            foreach (var highlight in _highlights)
            {
                drawingContext.DrawRectangle(HighlightFill, null, Scale(highlight, zoom));
            }
        }

        private static Rect Scale(Rect pageRect, double zoom)
        {
            return new Rect(pageRect.X * zoom, pageRect.Y * zoom, pageRect.Width * zoom, pageRect.Height * zoom);
        }

        private static Pen CreateBandPen()
        {
            var pen = new Pen(
                OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey),
                OverlayResources.Get<double>(OverlayResources.PenWidthKey));
            pen.Freeze();
            return pen;
        }

        private static Brush CreateHighlight()
        {
            var fill = (SolidColorBrush)OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey).Clone();
            fill.Opacity = 0.35;
            fill.Freeze();
            return fill;
        }
    }
}
