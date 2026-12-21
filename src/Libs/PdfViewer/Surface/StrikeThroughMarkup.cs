using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StrikeThroughMarkup : StrokeMarkup
{
    private const double OffsetFraction = 0.74;

    private readonly BandList _bands;

    public StrikeThroughMarkup(IReadOnlyList<Rect> bands, SurfaceStroke stroke)
        : base(stroke)
    {
        _bands = new BandList(bands);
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
            var drawn = BandOffset.Apply(band, OffsetFraction);
            var y = drawn.Top + (drawn.Height / 2);
            context.DrawLine(pen, new Point(drawn.Left, y), new Point(drawn.Right, y));
        }
    }

    public override DrawingGroup Adorners()
    {
        return _bands.Adorners();
    }

    internal static StrikeThroughMarkup Restore(IReadOnlyList<Rect> bands, SurfaceStroke stroke)
    {
        return new StrikeThroughMarkup(bands, stroke);
    }
}
