using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StrikeThroughMarkup : StrokeMarkup
{
    private readonly BandList _bands;
    private readonly BandOffset _offset;

    public StrikeThroughMarkup(IReadOnlyList<Rect> bands, SurfaceStroke stroke, BandOffset offset)
        : base(stroke)
    {
        ArgumentNullException.ThrowIfNull(offset);
        _bands = new BandList(bands);
        _offset = offset;
    }

    public IReadOnlyList<Rect> Bands => _bands.Bands;

    public override Rect Bounds => _bands.Bounds;

    public override bool HitTest(Point point)
    {
        return _bands.HitTest(point);
    }

    public override bool HitsHandle(Point point)
    {
        return false;
    }

    public override void Translate(Vector offset)
    {
        _bands.Translate(offset);
    }

    public override void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var pen = StrokePen();
        foreach (var band in _bands.Bands)
        {
            var drawn = _offset.Apply(band);
            var y = drawn.Top + (drawn.Height / 2);
            context.DrawLine(pen, new Point(drawn.Left, y), new Point(drawn.Right, y));
        }
    }

    public override DrawingGroup Adorners()
    {
        return _bands.Adorners();
    }

    internal static StrikeThroughMarkup Restore(IReadOnlyList<Rect> bands, SurfaceStroke stroke, BandOffset offset)
    {
        return new StrikeThroughMarkup(bands, stroke, offset);
    }
}
