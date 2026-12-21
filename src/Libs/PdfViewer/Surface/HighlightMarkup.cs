using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightMarkup : IMarkup
{
    private const double OffsetFraction = 0.74;

    private readonly BandList _bands;
    private Color _color;

    public HighlightMarkup(IReadOnlyList<Rect> bands, Color color)
    {
        _bands = new BandList(bands);
        _color = color;
    }

    public Color Color => _color;

    public IReadOnlyList<Rect> Bands => _bands.Bands;

    public Rect Bounds => _bands.Bounds;

    public bool HitTest(Point point)
    {
        return _bands.HitTest(point);
    }

    public bool HitsHandle(Point point)
    {
        return false;
    }

    public void Translate(Vector offset)
    {
        _bands.Translate(offset);
    }

    public void ApplyColor(Color color)
    {
        _color = color;
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var brush = new SolidColorBrush(_color)
        {
            Opacity = OverlayResources.Get<double>(OverlayResources.HighlightOpacityKey)
        };
        brush.Freeze();
        foreach (var band in _bands.Bands)
        {
            context.DrawRectangle(brush, null, BandOffset.Apply(band, OffsetFraction));
        }
    }

    public DrawingGroup Adorners()
    {
        return _bands.Adorners();
    }

    internal static HighlightMarkup Restore(IReadOnlyList<Rect> bands, Color color)
    {
        return new HighlightMarkup(bands, color);
    }
}
