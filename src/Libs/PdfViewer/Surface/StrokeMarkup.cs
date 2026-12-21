using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal abstract class StrokeMarkup : IMarkup, IFilledMarkup
{
    private SurfaceStroke _stroke;

    protected StrokeMarkup(SurfaceStroke stroke)
    {
        _stroke = stroke;
    }

    public Color Color => _stroke.Color;

    public double Thickness => _stroke.Thickness;

    public Color Fill => _stroke.Fill;

    public double FillOpacity => _stroke.FillOpacity;

    public double Scallop => _stroke.Scallop;

    public double ArrowSize => _stroke.ArrowSize;

    public bool Invert => _stroke.Invert;

    public SurfaceStroke Stroke => _stroke;

    public abstract Rect Bounds { get; }

    public abstract bool HitTest(Point point);

    public abstract bool HitsHandle(Point point);

    public abstract void Translate(Vector offset);

    public abstract void Draw(DrawingContext context);

    public abstract DrawingGroup Adorners();

    public void ApplyStroke(Color color, double thickness)
    {
        _stroke = new SurfaceStroke(color, thickness, _stroke.Fill, _stroke.FillOpacity, _stroke.Scallop, _stroke.ArrowSize, _stroke.Invert);
    }

    public void ApplyFill(Color fill, double fillOpacity)
    {
        _stroke = new SurfaceStroke(_stroke.Color, _stroke.Thickness, fill, fillOpacity, _stroke.Scallop, _stroke.ArrowSize, _stroke.Invert);
    }

    public void ApplyScallop(double scallop)
    {
        _stroke = new SurfaceStroke(_stroke.Color, _stroke.Thickness, _stroke.Fill, _stroke.FillOpacity, scallop, _stroke.ArrowSize, _stroke.Invert);
    }

    public void ApplyArrowSize(double arrowSize)
    {
        _stroke = new SurfaceStroke(_stroke.Color, _stroke.Thickness, _stroke.Fill, _stroke.FillOpacity, _stroke.Scallop, arrowSize, _stroke.Invert);
    }

    public void ApplyInvert(bool invert)
    {
        _stroke = new SurfaceStroke(_stroke.Color, _stroke.Thickness, _stroke.Fill, _stroke.FillOpacity, _stroke.Scallop, _stroke.ArrowSize, invert);
    }

    protected Pen StrokePen()
    {
        return _stroke.CreatePen();
    }

    protected Brush? FillBrush()
    {
        return SurfaceFill.Brush(_stroke.Fill, _stroke.FillOpacity);
    }
}
