using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class StrokeMarkup : IMarkup
{
    private SurfaceStroke _stroke;

    protected StrokeMarkup(SurfaceStroke stroke)
    {
        _stroke = stroke;
    }

    public Color Color => _stroke.Color;

    public double Thickness => _stroke.Thickness;

    public abstract Rect Bounds { get; }

    public abstract bool HitTest(Point point);

    public abstract bool HitsHandle(Point point);

    public abstract void Translate(Vector offset);

    public abstract void Draw(DrawingContext context);

    public abstract DrawingGroup Adorners();

    public void ApplyStroke(Color color, double thickness)
    {
        _stroke = new SurfaceStroke(color, thickness, _stroke.Fill, _stroke.FillOpacity, _stroke.Scallop);
    }

    protected Pen StrokePen()
    {
        return _stroke.CreatePen();
    }
}
