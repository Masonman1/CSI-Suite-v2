using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

public sealed partial class PdfViewerControl : UserControl, IDisposable
{
    private const double MinZoom = 0.25;
    private const double MaxZoom = 4;
    private const double WheelFactor = 1.1;
    private const string BookmarkDragFormat = "PdfViewer.Bookmark";

    private static readonly IReadOnlyList<PdfBookmark> EmptyBookmarks = Array.Empty<PdfBookmark>();

    private static readonly DependencyPropertyKey BookmarksPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Bookmarks),
            typeof(IReadOnlyList<PdfBookmark>),
            typeof(PdfViewerControl),
            new PropertyMetadata(EmptyBookmarks));

    public static readonly DependencyProperty BookmarksProperty = BookmarksPropertyKey.DependencyProperty;

    private readonly PdfPageRenderer _renderer = new();
    private readonly CropSession _crop = new();
    private int _currentPage;
    private double _zoom = 1;
    private bool _disposed;
    private bool _panning;
    private bool _cropping;
    private bool _cropDragging;
    private Point _panOrigin;
    private double _panStartHorizontal;
    private double _panStartVertical;
    private PdfBookmark? _dragBookmark;
    private Point _dragOrigin;
    private TextBox? _renameBox;
    private PdfBookmark? _renameTarget;
    private string? _sourcePath;

    public PdfViewerControl()
    {
        InitializeComponent();
        CropLayer = new CropOverlay();
        PageHost.Children.Add(CropLayer);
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
        Unloaded += OnUnloaded;
    }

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

            _currentPage = value;
            if (_cropping)
            {
                EndCropDrag();
                _crop.Clear();
            }

            Render();
        }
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
            Render();
        }
    }

    // Page space: top-left of the current page, Y down, DIPs at zoom 1.
    public event EventHandler<Rect>? CropConfirmed;

    public event EventHandler<byte[]>? CropCompleted;

    public byte[] CreateCroppedPdf(Rect pageRectangle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (PageCount == 0)
        {
            throw new InvalidOperationException("No document is open.");
        }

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
            throw new InvalidOperationException("No document is open.");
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

    public void BeginCrop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (PageCount == 0)
        {
            throw new InvalidOperationException("No document is open.");
        }

        CloseRename();
        EndCropDrag();
        _cropping = true;
        _crop.Clear();
        ApplyCropOverlay();
        Focus();
    }

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _renderer.Load(path);
        _sourcePath = path;
        _zoom = 1;
        _currentPage = PageCount == 0 ? 0 : 1;
        _cropping = false;
        EndCropDrag();
        _crop.Clear();
        ShowBookmarks(_renderer.Bookmarks);
        Render();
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
        _cropping = false;
        _cropDragging = false;
        ShowBookmarks(EmptyBookmarks);
        Outline.SelectedItemChanged -= OnBookmarkSelected;
        Outline.PreviewMouseLeftButtonDown -= OnOutlinePress;
        Outline.PreviewMouseMove -= OnOutlineDrag;
        Outline.PreviewMouseLeftButtonUp -= OnOutlineRelease;
        Outline.PreviewMouseRightButtonDown -= OnOutlineMenu;
        Outline.DragOver -= OnOutlineDragOver;
        Outline.Drop -= OnOutlineDrop;
        Unloaded -= OnUnloaded;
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

        _crop.Clear();
        ApplyCropOverlay();
        _renderer.Dispose();
        PageImage.Source = null;
    }

    private void EnsureDocument()
    {
        if (PageCount == 0)
        {
            throw new InvalidOperationException("No document is open.");
        }
    }

    private void ShowBookmarks(IReadOnlyList<PdfBookmark> bookmarks)
    {
        CloseRename();
        SetValue(BookmarksPropertyKey, bookmarks);
        Outline.ItemsSource = bookmarks;
        Outline.Visibility = bookmarks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnAddRoot(object sender, RoutedEventArgs e)
    {
        AddFromUi(null);
    }

    private void AddFromUi(PdfBookmark? parent)
    {
        if (_disposed || _cropping || PageCount == 0)
        {
            return;
        }

        AddBookmark(parent, "Bookmark", CurrentPage);
    }

    private void OnPageMenu(object sender, ContextMenuEventArgs e)
    {
        if (_disposed || _cropping || PageCount == 0)
        {
            e.Handled = true;
        }
    }

    private void OnOutlineMenu(object sender, MouseButtonEventArgs e)
    {
        if (_cropping)
        {
            e.Handled = true;
            return;
        }

        Outline.ContextMenu = MenuFor(BookmarkUnder(e.OriginalSource));
    }

    private ContextMenu MenuFor(PdfBookmark? bookmark)
    {
        var menu = new ContextMenu();
        if (bookmark is null)
        {
            menu.Items.Add(Menu("Add bookmark", (_, _) => AddFromUi(null)));
            return menu;
        }

        menu.Items.Add(Menu("Rename", (_, _) => BeginRename(bookmark)));
        menu.Items.Add(Menu("Add bookmark", (_, _) => AddFromUi(bookmark)));
        menu.Items.Add(Menu("Delete", (_, _) => DeleteBookmark(bookmark)));
        return menu;
    }

    private static MenuItem Menu(string header, RoutedEventHandler click)
    {
        var item = new MenuItem { Header = header };
        item.Click += click;
        return item;
    }

    private void OnOutlinePress(object sender, MouseButtonEventArgs e)
    {
        if (_cropping || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _dragBookmark = BookmarkUnder(e.OriginalSource);
        _dragOrigin = e.GetPosition(Outline);
    }

    private void OnOutlineDrag(object sender, MouseEventArgs e)
    {
        if (_cropping || _dragBookmark is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(Outline);
        if (Math.Abs(position.X - _dragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - _dragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var bookmark = _dragBookmark;
        _dragBookmark = null;
        var data = new DataObject();
        data.SetData(BookmarkDragFormat, bookmark, false);
        DragDrop.DoDragDrop(Outline, data, DragDropEffects.Move);
    }

    private void OnOutlineRelease(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _dragBookmark = null;
        }
    }

    private void OnOutlineDragOver(object sender, DragEventArgs e)
    {
        e.Effects = DropEffect(e);
        e.Handled = true;
    }

    private void OnOutlineDrop(object sender, DragEventArgs e)
    {
        if (DropEffect(e) != DragDropEffects.Move || e.Data.GetData(BookmarkDragFormat) is not PdfBookmark bookmark)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        ReparentBookmark(bookmark, BookmarkUnder(e.OriginalSource));
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private DragDropEffects DropEffect(DragEventArgs e)
    {
        if (_disposed || _cropping || e.Data.GetData(BookmarkDragFormat) is not PdfBookmark bookmark)
        {
            return DragDropEffects.None;
        }

        return PdfBookmarkEdits.CanReparent(Bookmarks, bookmark, BookmarkUnder(e.OriginalSource))
            ? DragDropEffects.Move
            : DragDropEffects.None;
    }

    private void BeginRename(PdfBookmark bookmark)
    {
        if (_disposed || _cropping || PageCount == 0)
        {
            return;
        }

        CloseRename();
        Outline.UpdateLayout();
        var item = Container(Outline, bookmark);
        if (item is null)
        {
            return;
        }

        var text = Header(item, bookmark);
        if (text?.Parent is not Grid grid)
        {
            return;
        }

        var box = new TextBox { Text = bookmark.Title };
        box.LostKeyboardFocus += OnRenameLostFocus;
        _renameBox = box;
        _renameTarget = bookmark;
        grid.Children.Add(box);
        box.Focus();
        box.SelectAll();
    }

    private void OnRenameLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        CommitRename();
    }

    private void CommitRename()
    {
        if (_renameBox is null || _renameTarget is null)
        {
            return;
        }

        var bookmark = _renameTarget;
        var title = _renameBox.Text;
        CloseRename();
        RenameBookmark(bookmark, title);
    }

    private void CloseRename()
    {
        if (_renameBox is null)
        {
            return;
        }

        var box = _renameBox;
        _renameBox = null;
        _renameTarget = null;
        box.LostKeyboardFocus -= OnRenameLostFocus;
        if (box.Parent is Panel panel)
        {
            panel.Children.Remove(box);
        }
    }

    private static PdfBookmark? BookmarkUnder(object? source)
    {
        var current = source as DependencyObject;
        while (current is not null)
        {
            if (current is TreeViewItem item && item.DataContext is PdfBookmark bookmark)
            {
                return bookmark;
            }

            current = current is Visual visual
                ? VisualTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private static TreeViewItem? Container(ItemsControl parent, PdfBookmark bookmark)
    {
        parent.UpdateLayout();
        foreach (var entry in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(entry) is not TreeViewItem node)
            {
                continue;
            }

            if (ReferenceEquals(entry, bookmark))
            {
                return node;
            }

            var nested = Container(node, bookmark);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static TextBlock? Header(DependencyObject parent, PdfBookmark bookmark)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is TextBlock text && ReferenceEquals(text.DataContext, bookmark))
            {
                return text;
            }

            var nested = Header(child, bookmark);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnBookmarkSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_disposed)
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

    private void Render()
    {
        if (_disposed || _currentPage < 1)
        {
            PageImage.Source = null;
            ApplyCropOverlay();
            return;
        }

        var image = _renderer.Render(_currentPage, _zoom);
        var bitmap = new WriteableBitmap(image.Width, image.Height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(
            new Int32Rect(0, 0, image.Width, image.Height),
            image.Pixels,
            image.Width * 4,
            0);
        bitmap.Freeze();
        PageImage.Source = bitmap;
        ApplyCropOverlay();
    }

    private void ApplyCropOverlay()
    {
        if (_crop.Rectangle is Rect rect)
        {
            CropLayer.Show(rect, _zoom);
        }
        else
        {
            CropLayer.Hide();
        }
    }

    private void ConfirmCrop()
    {
        if (!_cropping)
        {
            return;
        }

        EndCropDrag();
        if (_crop.Rectangle is not Rect rect || rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        var pdf = CreateCroppedPdf(rect);
        _cropping = false;
        _crop.Clear();
        ApplyCropOverlay();
        CropConfirmed?.Invoke(this, rect);
        CropCompleted?.Invoke(this, pdf);
    }

    private void CancelCrop()
    {
        if (!_cropping)
        {
            return;
        }

        EndCropDrag();
        _cropping = false;
        _crop.Clear();
        ApplyCropOverlay();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_cropping)
        {
            if (e.Key == Key.Enter)
            {
                ConfirmCrop();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CancelCrop();
                e.Handled = true;
            }

            return;
        }

        if (_renameBox is not null)
        {
            if (e.Key == Key.Enter)
            {
                CommitRename();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CloseRename();
                e.Handled = true;
            }

            return;
        }

        if (!Outline.IsKeyboardFocusWithin)
        {
            return;
        }

        if (e.Key == Key.F2 && Outline.SelectedItem is PdfBookmark rename)
        {
            BeginRename(rename);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && Outline.SelectedItem is PdfBookmark remove)
        {
            DeleteBookmark(remove);
            e.Handled = true;
        }
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (_disposed || PageCount == 0 || e.Delta == 0)
        {
            return;
        }

        var pageX = 0d;
        var pageY = 0d;
        if (PageImage.ActualWidth > 0 && PageImage.ActualHeight > 0)
        {
            var pagePoint = e.GetPosition(PageImage);
            pageX = pagePoint.X / PageImage.ActualWidth;
            pageY = pagePoint.Y / PageImage.ActualHeight;
        }

        var viewportPoint = e.GetPosition(Viewport);
        var factor = e.Delta > 0 ? WheelFactor : 1d / WheelFactor;
        var next = Math.Clamp(_zoom * factor, MinZoom, MaxZoom);
        var changed = next != _zoom;
        Zoom = next;
        if (changed)
        {
            Viewport.UpdateLayout();
            if (PageImage.Source is BitmapSource bitmap)
            {
                Viewport.ScrollToHorizontalOffset((pageX * bitmap.Width) - viewportPoint.X);
                Viewport.ScrollToVerticalOffset((pageY * bitmap.Height) - viewportPoint.Y);
            }
        }

        e.Handled = true;
    }

    private void OnPanStart(object sender, MouseButtonEventArgs e)
    {
        if (_disposed || PageCount == 0 || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (_cropping && TryGetPagePoint(e, out var pagePoint))
        {
            _crop.Press(pagePoint, PageSize(), CropOverlay.HandleScreenSize / _zoom);
            _cropDragging = true;
            ApplyCropOverlay();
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
        if (_cropDragging)
        {
            _crop.Move(ToPage(e.GetPosition(PageImage)), PageSize());
            ApplyCropOverlay();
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

        if (_cropDragging)
        {
            EndCropDrag();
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

    private void EndCropDrag()
    {
        if (!_cropDragging)
        {
            return;
        }

        _cropDragging = false;
        _crop.Release();
        ApplyCropOverlay();
        if (Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }
    }

    private bool TryGetPagePoint(MouseEventArgs e, out Point pagePoint)
    {
        pagePoint = default;
        if (PageImage.Source is not BitmapSource bitmap || _zoom <= 0)
        {
            return false;
        }

        var view = e.GetPosition(PageImage);
        if (view.X < 0 || view.Y < 0 || view.X > bitmap.Width || view.Y > bitmap.Height)
        {
            return false;
        }

        pagePoint = ToPage(view);
        return true;
    }

    private Point ToPage(Point viewPoint)
    {
        return new Point(viewPoint.X / _zoom, viewPoint.Y / _zoom);
    }

    private Size PageSize()
    {
        if (PageImage.Source is not BitmapSource bitmap || _zoom <= 0)
        {
            return new Size(0, 0);
        }

        return new Size(bitmap.Width / _zoom, bitmap.Height / _zoom);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Dispose();
    }
}
