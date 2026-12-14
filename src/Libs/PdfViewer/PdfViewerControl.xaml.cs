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

    private readonly PdfPageRenderer _renderer = new();
    private int _currentPage;
    private double _zoom = 1;
    private bool _disposed;
    private bool _panning;
    private Point _panOrigin;
    private double _panStartHorizontal;
    private double _panStartVertical;

    public PdfViewerControl()
    {
        InitializeComponent();
        Viewport.PreviewMouseWheel += OnWheel;
        Viewport.PreviewMouseLeftButtonDown += OnPanStart;
        Viewport.PreviewMouseMove += OnPanMove;
        Viewport.PreviewMouseLeftButtonUp += OnPanEnd;
        Viewport.LostMouseCapture += OnLostMouseCapture;
        Unloaded += OnUnloaded;
    }

    public int PageCount => _renderer.PageCount;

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

    public void Load(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _renderer.Load(path);
        _zoom = 1;
        _currentPage = PageCount == 0 ? 0 : 1;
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
        Unloaded -= OnUnloaded;
        Viewport.PreviewMouseWheel -= OnWheel;
        Viewport.PreviewMouseLeftButtonDown -= OnPanStart;
        Viewport.PreviewMouseMove -= OnPanMove;
        Viewport.PreviewMouseLeftButtonUp -= OnPanEnd;
        Viewport.LostMouseCapture -= OnLostMouseCapture;
        if (Viewport.IsMouseCaptured)
        {
            Viewport.ReleaseMouseCapture();
        }

        _renderer.Dispose();
        PageImage.Source = null;
    }

    private void Render()
    {
        if (_disposed || _currentPage < 1)
        {
            PageImage.Source = null;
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

        _panning = true;
        _panOrigin = e.GetPosition(Viewport);
        _panStartHorizontal = Viewport.HorizontalOffset;
        _panStartVertical = Viewport.VerticalOffset;
        Viewport.CaptureMouse();
        e.Handled = true;
    }

    private void OnPanMove(object sender, MouseEventArgs e)
    {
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
        if (!_panning || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        EndPan();
        e.Handled = true;
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        EndPan();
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

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Dispose();
    }
}
