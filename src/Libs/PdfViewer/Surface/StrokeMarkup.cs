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
        _stroke = new SurfaceStroke
        {
            Color = color,
            Thickness = thickness,
            Fill = _stroke.Fill,
            FillOpacity = _stroke.FillOpacity,
            Scallop = _stroke.Scallop,
            ArrowSize = _stroke.ArrowSize,
            Invert = _stroke.Invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    public void ApplyFill(Color fill, double fillOpacity)
    {
        _stroke = new SurfaceStroke
        {
            Color = _stroke.Color,
            Thickness = _stroke.Thickness,
            Fill = fill,
            FillOpacity = fillOpacity,
            Scallop = _stroke.Scallop,
            ArrowSize = _stroke.ArrowSize,
            Invert = _stroke.Invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    public void ApplyScallop(double scallop)
    {
        _stroke = new SurfaceStroke
        {
            Color = _stroke.Color,
            Thickness = _stroke.Thickness,
            Fill = _stroke.Fill,
            FillOpacity = _stroke.FillOpacity,
            Scallop = scallop,
            ArrowSize = _stroke.ArrowSize,
            Invert = _stroke.Invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    public void ApplyArrowSize(double arrowSize)
    {
        _stroke = new SurfaceStroke
        {
            Color = _stroke.Color,
            Thickness = _stroke.Thickness,
            Fill = _stroke.Fill,
            FillOpacity = _stroke.FillOpacity,
            Scallop = _stroke.Scallop,
            ArrowSize = arrowSize,
            Invert = _stroke.Invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    public void ApplyInvert(bool invert)
    {
        _stroke = new SurfaceStroke
        {
            Color = _stroke.Color,
            Thickness = _stroke.Thickness,
            Fill = _stroke.Fill,
            FillOpacity = _stroke.FillOpacity,
            Scallop = _stroke.Scallop,
            ArrowSize = _stroke.ArrowSize,
            Invert = invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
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
