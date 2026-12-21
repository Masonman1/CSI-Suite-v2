using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class BandList
{
    private readonly List<Rect> _bands;

    public BandList(IReadOnlyList<Rect> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        if (bands.Count == 0)
        {
            throw new ArgumentException("Bands are required.", nameof(bands));
        }

        _bands = new List<Rect>(bands.Count);
        foreach (var band in bands)
        {
            if (!double.IsFinite(band.X) || !double.IsFinite(band.Y) || !double.IsFinite(band.Width) || !double.IsFinite(band.Height)
                || band.Width <= 0 || band.Height <= 0)
            {
                throw new ArgumentException("Bands are required.", nameof(bands));
            }

            _bands.Add(band);
        }
    }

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

    public void Translate(Vector offset)
    {
        for (var index = 0; index < _bands.Count; index++)
        {
            _bands[index] = Rect.Offset(_bands[index], offset);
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
}
