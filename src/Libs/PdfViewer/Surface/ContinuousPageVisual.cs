using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class ContinuousPageVisual : FrameworkElement
{
    private readonly VisualCollection _children;
    private readonly DrawingVisual _content = new();
    private Size _page;
    private double _zoom = 1;
    private double _gap;
    private BitmapSource? _image;
    private Rect _clip;
    private PageSurface? _surface;
    private IReadOnlyList<PageFragment> _fragments = [];

    public ContinuousPageVisual()
    {
        _children = new VisualCollection(this);
        _children.Add(_content);
        ClipToBounds = true;
        HorizontalAlignment = HorizontalAlignment.Left;
        Unloaded += OnUnloaded;
    }

    public int Page { get; private set; }

    internal BitmapSource? ClipImage => _image;

    internal PageSurface? Surface => _surface;

    public void Show(int page, Size size, double zoom, double gap, double left)
    {
        if (Page != 0 && Page != page)
        {
            ClearClip();
        }

        Page = page;
        _page = size;
        _zoom = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        _gap = gap;
        Margin = new Thickness(left > 0 && double.IsFinite(left) ? left : 0, 0, 0, 0);
        InvalidateMeasure();
        Draw();
        ReleaseIfOffScreen();
    }

    public void ApplyClip(BitmapSource image, Rect clip)
    {
        ArgumentNullException.ThrowIfNull(image);
        _image = image;
        _clip = clip;
        Draw();
    }

    public void ApplySurface(PageSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        Draw();
    }

    internal void SetFragments(IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        _fragments = fragments;
        Draw();
    }

    public void ClearClip()
    {
        _image = null;
        _clip = default;
        _surface = null;
        _fragments = [];
        Draw();
    }

    protected override int VisualChildrenCount => _children.Count;

    protected override Visual GetVisualChild(int index) => _children[index];

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = _page.Width * _zoom;
        var height = (_page.Height * _zoom) + _gap;
        if (!double.IsFinite(width) || width < 0)
        {
            width = 0;
        }

        if (!double.IsFinite(height) || height < 0)
        {
            height = 0;
        }

        return new Size(width, height);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ClearClip();
    }

    private void ReleaseIfOffScreen()
    {
        if (_image is null && _surface is null)
        {
            return;
        }

        if (OffScreen())
        {
            ClearClip();
        }
    }

    private bool OffScreen()
    {
        var scroll = ScrollOwner();
        if (scroll is null || scroll.ViewportWidth <= 0 || scroll.ViewportHeight <= 0)
        {
            return false;
        }

        var width = _page.Width * _zoom;
        var height = _page.Height * _zoom;
        if (width <= 0 || height <= 0 || !double.IsFinite(width) || !double.IsFinite(height))
        {
            return false;
        }

        if (!IsDescendantOf(scroll))
        {
            return false;
        }

        var bounds = TransformToAncestor(scroll).TransformBounds(new Rect(0, 0, width, height));
        var view = new Rect(0, 0, scroll.ViewportWidth, scroll.ViewportHeight);
        var hit = Rect.Intersect(bounds, view);
        return hit.IsEmpty || hit.Width <= 0 || hit.Height <= 0;
    }

    private ScrollViewer? ScrollOwner()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is ScrollViewer scroll)
            {
                return scroll;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private void Draw()
    {
        using var context = _content.RenderOpen();
        if (_page.Width <= 0 || _page.Height <= 0)
        {
            return;
        }

        var page = new Rect(0, 0, _page.Width * _zoom, _page.Height * _zoom);
        context.DrawRectangle(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.PageFillKey),
            null,
            page);
        if (_image is not null && _clip.Width > 0 && _clip.Height > 0)
        {
            context.DrawImage(
                _image,
                new Rect(_clip.X * _zoom, _clip.Y * _zoom, _clip.Width * _zoom, _clip.Height * _zoom));
        }
        else if (_surface is { IsRendered: true })
        {
            context.PushTransform(new ScaleTransform(_zoom, _zoom));
            context.DrawDrawing(_surface.Content);
            context.Pop();
        }

        if (_surface is null)
        {
            return;
        }

        context.PushTransform(new ScaleTransform(_zoom, _zoom));
        context.DrawDrawing(_surface.Highlights);
        if (!_surface.IsBitmap)
        {
            PageText.Draw(context, _surface.Content, _fragments);
        }

        context.DrawDrawing(_surface.Marks);
        context.Pop();
    }
}
