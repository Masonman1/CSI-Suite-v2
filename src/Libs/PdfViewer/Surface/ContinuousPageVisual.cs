using System.Windows;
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

    public ContinuousPageVisual()
    {
        _children = new VisualCollection(this);
        _children.Add(_content);
        ClipToBounds = true;
    }

    public int Page { get; private set; }

    public void Show(int page, Size size, double zoom, double gap)
    {
        Page = page;
        _page = size;
        _zoom = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        _gap = gap;
        InvalidateMeasure();
        Draw();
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

    public void ClearClip()
    {
        _image = null;
        _clip = default;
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
        context.DrawDrawing(_surface.Marks);
        context.Pop();
    }
}
