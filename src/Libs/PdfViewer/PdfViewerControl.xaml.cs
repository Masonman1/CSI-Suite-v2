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

    public void BeginCrop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (PageCount == 0)
        {
            throw new InvalidOperationException("No document is open.");
        }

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
        _panning = false;
        _cropping = false;
        _cropDragging = false;
        ShowBookmarks(EmptyBookmarks);
        Outline.SelectedItemChanged -= OnBookmarkSelected;
        Unloaded -= OnUnloaded;
        Viewport.PreviewMouseWheel -= OnWheel;
        Viewport.PreviewMouseLeftButtonDown -= OnPanStart;
        Viewport.PreviewMouseMove -= OnPanMove;
        Viewport.PreviewMouseLeftButtonUp -= OnPanEnd;
        Viewport.LostMouseCapture -= OnLostMouseCapture;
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

    private void ShowBookmarks(IReadOnlyList<PdfBookmark> bookmarks)
    {
        SetValue(BookmarksPropertyKey, bookmarks);
        Outline.ItemsSource = bookmarks;
        Outline.Visibility = bookmarks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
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
        if (!_cropping)
        {
            return;
        }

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
