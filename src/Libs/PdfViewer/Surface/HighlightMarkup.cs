using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightMarkup : IMarkup
{
    private readonly BandList _bands;
    private Color _color;
    private double _opacity;

    public HighlightMarkup(IReadOnlyList<Rect> bands, Color color, double opacity)
    {
        if (!SurfaceHighlightDefaults.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        _bands = new BandList(bands);
        _color = color;
        _opacity = opacity;
    }

    public Color Color => _color;

    public double Opacity => _opacity;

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

    public void ApplyOpacity(double opacity)
    {
        if (!SurfaceHighlightDefaults.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        _opacity = opacity;
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var brush = new SolidColorBrush(_color)
        {
            Opacity = _opacity
        };
        brush.Freeze();
        foreach (var band in _bands.Bands)
        {
            context.DrawRectangle(brush, null, BandOffset.Apply(band));
        }
    }

    public DrawingGroup Adorners()
    {
        return _bands.Adorners();
    }

    internal static HighlightMarkup Restore(IReadOnlyList<Rect> bands, Color color, double opacity)
    {
        return new HighlightMarkup(bands, color, opacity);
    }
}
