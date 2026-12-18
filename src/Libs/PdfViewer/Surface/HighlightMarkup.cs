using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class HighlightMarkup : IMarkup
{
    private readonly List<Rect> _bands;
    private Color _color;

    public HighlightMarkup(IReadOnlyList<Rect> bands, Color color)
    {
        ArgumentNullException.ThrowIfNull(bands);
        if (bands.Count == 0)
        {
            throw new ArgumentException("Highlight bands are required.", nameof(bands));
        }

        _bands = new List<Rect>(bands.Count);
        foreach (var band in bands)
        {
            if (!double.IsFinite(band.X) || !double.IsFinite(band.Y) || !double.IsFinite(band.Width) || !double.IsFinite(band.Height)
                || band.Width <= 0 || band.Height <= 0)
            {
                throw new ArgumentException("Highlight bands are required.", nameof(bands));
            }

            _bands.Add(band);
        }

        _color = color;
    }

    public Color Color => _color;

    public IReadOnlyList<Rect> Bands => _bands;

    public Rect Bounds
    {
        get
        {
            var bounds = _bands[0];
            for (var index = 1; index < _bands.Count; index++)
            {
                bounds = Rect.Union(bounds, _bands[index]);
            }

            return bounds;
        }
    }

    public bool HitTest(Point point)
    {
        foreach (var band in _bands)
        {
            if (band.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    public bool HitsHandle(Point point)
    {
        return false;
    }

    public void Translate(Vector offset)
    {
        for (var index = 0; index < _bands.Count; index++)
        {
            _bands[index] = Rect.Offset(_bands[index], offset);
        }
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
        foreach (var band in _bands)
        {
            context.DrawRectangle(brush, null, band);
        }
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = new Pen(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        context.DrawRectangle(null, pen, Bounds);
        return group;
    }

    internal static HighlightMarkup Restore(IReadOnlyList<Rect> bands, Color color)
    {
        return new HighlightMarkup(bands, color);
    }
}
