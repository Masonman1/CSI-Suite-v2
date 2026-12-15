using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PdfViewer;

public sealed partial class PdfViewerControl : UserControl, IDisposable
{
    private const double MinZoom = 0.25;
    private const double MaxZoom = 4;
    private const double WheelFactor = 1.1;
    public static readonly double OutlinePaneWidth = 180;
    public static readonly double OutlineMinWidth = 0;
    public static readonly double CanvasMinWidth = 180;
    public static readonly double SplitterWidth = 4;
    public static readonly Thickness CanvasInset = new(SplitterWidth, 0, 0, 0);
    public static readonly double NavigationIconSize = 24;
    public static readonly double NavigationBarHeight = 32;
    public static readonly double PageNumberWidth = 48;
    public static readonly Thickness NavigationGroupMargin = new(6, 0, 6, 0);

    private static readonly IReadOnlyList<PdfBookmark> EmptyBookmarks = Array.Empty<PdfBookmark>();

    private static readonly DependencyPropertyKey BookmarksPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Bookmarks),
            typeof(IReadOnlyList<PdfBookmark>),
            typeof(PdfViewerControl),
            new PropertyMetadata(EmptyBookmarks));

    public static readonly DependencyProperty BookmarksProperty = BookmarksPropertyKey.DependencyProperty;

    private readonly PdfPageRenderer _renderer = new();
    private readonly PageImageScale _scale = new();
    private readonly PageRenderReady _ready = new();
    private readonly PageDetailRender _detail;
    private readonly CropMode _crop = new();
    private readonly MarkupMode _markup = new();
    private readonly TextMarkupEditor _editor;
    private readonly OutlineDrag _drag = new();
    private readonly OutlineRename _rename;
    private readonly OutlineMenus _menus;

    private int _currentPage;
    private int _pageNumber = 1;
    private double _zoom = 1;
    private int _showDepth;
    private int _bookmarkRefresh;
    private int _layoutDepth;
    private bool _paintPending;
    private bool _disposed;
    private bool _panning;
    private Point _panOrigin;
    private double _panStartHorizontal;
    private double _panStartVertical;
    private string? _sourcePath;

    public PdfViewerControl()
    {
        InitializeComponent();
        _detail = new PageDetailRender(Dispatcher);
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
        _editor = new TextMarkupEditor(CommitText);
        Viewport.SizeChanged += OnViewportSizeChanged;
        Viewport.LayoutUpdated += OnViewportLayout;
        Viewport.PreviewMouseWheel += OnWheel;
        Viewport.PreviewMouseLeftButtonDown += OnPanStart;
        Viewport.PreviewMouseMove += OnPanMove;
        Viewport.PreviewMouseLeftButtonUp += OnPanEnd;
        Viewport.LostMouseCapture += OnLostMouseCapture;
        Viewport.ContextMenuOpening += OnPageMenu;
        Outline.PreviewMouseLeftButtonDown += OnOutlinePress;
        Outline.PreviewMouseMove += OnOutlineDrag;
        Outline.PreviewMouseLeftButtonUp += OnOutlineRelease;
        Outline.PreviewMouseRightButtonDown += OnOutlineMenu;
        Outline.DragOver += OnOutlineDragOver;
        Outline.Drop += OnOutlineDrop;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    internal MarkupOverlay MarkupLayer { get; }

    internal CropOverlay CropLayer { get; }

    public int PageCount => _renderer.PageCount;

    public IReadOnlyList<PdfBookmark> Bookmarks =>
        (IReadOnlyList<PdfBookmark>)GetValue(BookmarksProperty);

    public int CurrentPage
    {
        get => _currentPage;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (value < 1 || value > PageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            if (_currentPage == value)
            {
                return;
            }

            CloseTextEditor();
            if (_crop.IsActive)
            {
                ReleasePointerCapture(_crop.ClearRectangle());
            }

            ReleasePointerCapture(_markup.CancelDraft());
            ShowPage(value);
        }
    }

    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = value;
    }

    public double Zoom
    {
        get => _zoom;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (double.IsNaN(value) || value < MinZoom || value > MaxZoom)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            if (_zoom == value)
            {
                return;
            }

            _zoom = value;
            if (_currentPage < 1)
            {
                return;
            }

            _scale.Apply(PageImage, _zoom);
            ApplyMarkup();
            _crop.Apply(CropLayer, _zoom);
            _ready.Arm(_currentPage, _zoom, _paintPending, _scale, _detail, Sharpen);
        }
    }

    // Page space: top-left of the current page, Y down, DIPs at zoom 1.
    public event EventHandler<Rect>? CropConfirmed;

    public event EventHandler<byte[]>? CropCompleted;

    internal byte[] CreateCroppedPdf(Rect pageRectangle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureDocument();
        return PdfPageCropper.Crop(_renderer.CopyDocument(), _currentPage, pageRectangle);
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
        _crop.Apply(CropLayer, _zoom);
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
        _crop.Apply(CropLayer, _zoom);
        ReleasePointerCapture(ended);
        Focus();
    }

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _renderer.Load(path);
        _sourcePath = path;
        _zoom = 1;
        CloseTextEditor();
        var ended = _crop.Stop();
        ReleasePointerCapture(_markup.Clear() || ended);
        ShowBookmarks(_renderer.Bookmarks);
        _ready.Reset();
        _detail.Cancel();
        _scale.Cancel();
        _scale.Apply(PageImage, _zoom);
        ShowPage(PageCount == 0 ? 0 : 1);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sourcePath = null;
        _panning = false;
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
        Viewport.SizeChanged -= OnViewportSizeChanged;
        Viewport.LayoutUpdated -= OnViewportLayout;
        Viewport.PreviewMouseWheel -= OnWheel;
        Viewport.PreviewMouseLeftButtonDown -= OnPanStart;
        Viewport.PreviewMouseMove -= OnPanMove;
        Viewport.PreviewMouseLeftButtonUp -= OnPanEnd;
        Viewport.LostMouseCapture -= OnLostMouseCapture;
        Viewport.ContextMenuOpening -= OnPageMenu;
        PreviewKeyDown -= OnPreviewKeyDown;
        if (Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }

        ApplyMarkup();
        _crop.Apply(CropLayer, _zoom);
        _detail.Dispose();
        _scale.Clear(PageImage);
        _scale.Dispose();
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

        OutlineTree.Select(Outline, bookmarks, _currentPage);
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
            CurrentPage = page;
        }
    }

    private void OnViewportSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_disposed || !_paintPending)
        {
            return;
        }

        PaintAfterLayout();
    }

    private void OnViewportLayout(object? sender, EventArgs e)
    {
        if (_disposed || !_paintPending || Viewport.ViewportWidth <= 0 || Viewport.ViewportHeight <= 0)
        {
            return;
        }

        PaintAfterLayout();
    }

    private void PaintAfterLayout()
    {
        _layoutDepth++;
        try
        {
            ShowPage(_currentPage);
        }
        finally
        {
            _layoutDepth--;
        }
    }

    private void ShowPage(int page)
    {
        if (_disposed || _showDepth > 0)
        {
            return;
        }

        _showDepth++;
        try
        {
            _currentPage = page;
            OutlineTree.Select(Outline, Bookmarks, page);
            ApplyMarkup();
            _crop.Apply(CropLayer, _zoom);
            if (_ready.TryApply(
                _currentPage,
                _zoom,
                _paintPending,
                PageImage,
                _scale,
                _detail,
                () =>
                {
                    ApplyMarkup();
                    _crop.Apply(CropLayer, _zoom);
                },
                Sharpen))
            {
                return;
            }

            if (page < 1)
            {
                _paintPending = false;
                _ready.ClearBase();
                _detail.Cancel();
                _scale.Clear(PageImage);
                ApplyMarkup();
                _crop.Apply(CropLayer, _zoom);
                return;
            }

            if (_layoutDepth == 0 && IsLoaded && (Viewport.ViewportWidth <= 0 || Viewport.ViewportHeight <= 0))
            {
                UpdateLayout();
            }

            if (Viewport.ViewportWidth <= 0 || Viewport.ViewportHeight <= 0)
            {
                _paintPending = true;
                return;
            }

            if (_ready.BasedPage == page && _scale.RenderedZoom > 0)
            {
                _ready.Arm(_currentPage, _zoom, _paintPending, _scale, _detail, Sharpen);
                return;
            }

            _detail.Cancel();
            _scale.Cancel();
            _ready.ClearBase();
            _paintPending = false;
            var dips = _renderer.PageDipSize(page);
            var pageSize = new Size(dips.Width, dips.Height);
            var requested = page;
            _detail.Start(_renderer, requested, PageImageScale.FirstZoom, null, image =>
            {
                _ready.StoreBase(image, pageSize, PageImageScale.FirstZoom, requested);
                ShowPage(_currentPage);
            });
        }
        finally
        {
            _showDepth--;
        }
    }

    private void Sharpen(int page, double viewZoom)
    {
        _ready.Sharpen(
            page,
            viewZoom,
            _currentPage,
            _zoom,
            _disposed,
            _renderer,
            _scale,
            _detail,
            new Size(Viewport.ViewportWidth, Viewport.ViewportHeight),
            new Point(Viewport.HorizontalOffset, Viewport.VerticalOffset),
            () => ShowPage(_currentPage));
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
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
                    _crop.Apply(CropLayer, _zoom);
                }

                ReleasePointerCapture(endedDrag);
                if (confirmed)
                {
                    var pdf = CreateCroppedPdf(rect);
                    _crop.Finish();
                    _crop.Apply(CropLayer, _zoom);
                    CropConfirmed?.Invoke(this, rect);
                    CropCompleted?.Invoke(this, pdf);
                }
            },
            () =>
            {
                var ended = _crop.Cancel();
                _crop.Apply(CropLayer, _zoom);
                ReleasePointerCapture(ended);
            },
            () => _rename.Commit(),
            () => _rename.Close(),
            bookmark => _rename.Begin(Outline, bookmark, CanEditBookmarks()),
            DeleteBookmark);
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (_disposed || PageCount == 0 || e.Delta == 0)
        {
            return;
        }

        var pageX = 0d;
        var pageY = 0d;
        if (_scale.PageSize.Width > 0 && _scale.PageSize.Height > 0)
        {
            var pagePoint = e.GetPosition(PageImage);
            pageX = pagePoint.X / _scale.PageSize.Width;
            pageY = pagePoint.Y / _scale.PageSize.Height;
        }

        var viewportPoint = e.GetPosition(Viewport);
        var factor = e.Delta > 0 ? WheelFactor : 1d / WheelFactor;
        var next = Math.Clamp(_zoom * factor, MinZoom, MaxZoom);
        var changed = next != _zoom;
        Zoom = next;
        if (changed)
        {
            Viewport.UpdateLayout();
            var display = _scale.DisplaySize;
            Viewport.ScrollToHorizontalOffset((pageX * display.Width) - viewportPoint.X);
            Viewport.ScrollToVerticalOffset((pageY * display.Height) - viewportPoint.Y);
        }

        e.Handled = true;
    }

    private void OnPanStart(object sender, MouseButtonEventArgs e)
    {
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

        if (_markup.IsActive && TryGetPagePoint(e, out var markupPoint))
        {
            if (_markup.TryEdit(markupPoint, _currentPage, out var existing))
            {
                OpenEditor(existing, existing.Text, true);
                e.Handled = true;
                return;
            }

            _markup.Press(markupPoint, _scale.PageSize);
            ApplyMarkup();
            Viewport.CaptureMouse();
            e.Handled = true;
            return;
        }

        if (_crop.IsActive && TryGetPagePoint(e, out var pagePoint))
        {
            _crop.Press(pagePoint, _scale.PageSize, OverlayResources.Get<double>(OverlayResources.HandleSizeKey) / _zoom);
            _crop.Apply(CropLayer, _zoom);
            Viewport.CaptureMouse();
            e.Handled = true;
            return;
        }

        _panning = true;
        _panOrigin = e.GetPosition(Viewport);
        _panStartHorizontal = Viewport.HorizontalOffset;
        _panStartVertical = Viewport.VerticalOffset;
        Viewport.CaptureMouse();
        e.Handled = true;
    }

    private void OnPanMove(object sender, MouseEventArgs e)
    {
        var pagePoint = _scale.ToPage(e.GetPosition(PageImage));
        if (_markup.Move(pagePoint, _scale.PageSize))
        {
            ApplyMarkup();
            e.Handled = true;
            return;
        }

        if (_crop.Move(pagePoint, _scale.PageSize))
        {
            _crop.Apply(CropLayer, _zoom);
            e.Handled = true;
            return;
        }

        if (!_panning)
        {
            return;
        }

        var delta = e.GetPosition(Viewport) - _panOrigin;
        Viewport.ScrollToHorizontalOffset(_panStartHorizontal - delta.X);
        Viewport.ScrollToVerticalOffset(_panStartVertical - delta.Y);
        e.Handled = true;
    }

    private void OnPanEnd(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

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

        if (!_panning)
        {
            return;
        }

        EndPan();
        e.Handled = true;
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        EndPan();
        EndMarkupDrag();
        EndCropDrag();
    }

    private void EndPan()
    {
        if (!_panning)
        {
            return;
        }

        _panning = false;
        if (Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }
    }

    private bool EndCropDrag()
    {
        if (!_crop.Release())
        {
            return false;
        }

        _crop.Apply(CropLayer, _zoom);
        ReleasePointerCapture(true);
        return true;
    }

    private bool EndMarkupDrag()
    {
        if (!_markup.Release(_currentPage))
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
        _markup.Apply(MarkupLayer, _currentPage, _zoom);
        _editor.Apply(_zoom, _markup.FontSize, _markup.Color);
    }

    private void CommitText(string text)
    {
        _markup.Commit(text);
        ApplyMarkup();
    }

    private void OpenEditor(TextMarkup placement, string text, bool select)
    {
        _editor.Open(PageHost, placement, text, select, _zoom, _markup.FontSize, _markup.Color);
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
        return _scale.TryToPage(PageImage, e.GetPosition(PageImage), _zoom, out pagePoint);
    }

    private void OnUnsplit(object sender, RoutedEventArgs e)
    {
    }

    private void OnSplitVertical(object sender, RoutedEventArgs e)
    {
    }

    private void OnSplitHorizontal(object sender, RoutedEventArgs e)
    {
    }

    private void OnOneFullPage(object sender, RoutedEventArgs e)
    {
    }

    private void OnScrollingPages(object sender, RoutedEventArgs e)
    {
    }

    private void OnPan(object sender, RoutedEventArgs e)
    {
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
    }

    private void OnSelectText(object sender, RoutedEventArgs e)
    {
    }

    private void OnZoomTool(object sender, RoutedEventArgs e)
    {
    }

    private void OnFirstPage(object sender, RoutedEventArgs e)
    {
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e)
    {
    }

    private void OnNextPage(object sender, RoutedEventArgs e)
    {
    }

    private void OnLastPage(object sender, RoutedEventArgs e)
    {
    }

    private void OnPreviousView(object sender, RoutedEventArgs e)
    {
    }

    private void OnNextView(object sender, RoutedEventArgs e)
    {
    }
}
