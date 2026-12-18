using System.Windows;
using System.Windows.Media;
using PdfLibrary.Document;
using PdfLibrary.Rendering.Wpf;

namespace PdfViewer;

internal sealed class PageSurface
{
    private readonly ContainerVisual _visual = new();
    private readonly MarkupLayer _layer;
    private readonly SurfaceSelection _selection = new();
    private readonly MarkupMove _move;
    private SurfaceTool? _tool;
    private double _zoom = 1;
    private double _panX;
    private double _panY;

    public PageSurface(MarkupLayer? layer = null)
    {
        _layer = layer ?? new MarkupLayer();
        Content = new DrawingGroup();
        Markup = _layer.Drawing;
        Overlay = new DrawingGroup();
        Adorners = new DrawingGroup();
        _move = new MarkupMove(_layer, Overlay);
        _visual.Children.Add(Host(Content));
        _visual.Children.Add(Host(Markup));
        _visual.Children.Add(Host(Overlay));
        _visual.Children.Add(Host(Adorners));
        _visual.Transform = Transform.Identity;
    }

    public DrawingGroup Content { get; }

    public DrawingGroup Markup { get; }

    public DrawingGroup Overlay { get; }

    public DrawingGroup Adorners { get; }

    public event EventHandler? SelectionChanged;

    public IMarkup? Selected => _selection.Selected;

    public Transform Transform
    {
        get => _visual.Transform;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _visual.Transform = value;
        }
    }

    public void SetZoom(double zoom)
    {
        _zoom = zoom;
        ApplyTransform();
    }

    public void Pan(double x, double y)
    {
        _panX = x;
        _panY = y;
        ApplyTransform();
    }

    public void Render(PdfPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        var drawing = page.RenderToDrawing(VectorPage.DipScale);
        using var context = Content.Open();
        context.DrawDrawing(drawing);
    }

    public void Attach(SurfaceTool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);
        if (_move.Active)
        {
            _move.End();
        }

        _tool = tool;
        _selection.Clear(Adorners);
        using (Overlay.Open())
        {
        }

        NotifySelection();
    }

    public void UpdateStroke(StrokeMarkup markup, Color color, double thickness)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyStroke(color, thickness);
        _layer.Rebuild();
        _selection.Show(Adorners);
    }

    public bool TryDisplayedStroke(SurfaceToolDefaults defaults, out Color color, out double thickness)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        if (!defaults.ShowsStroke)
        {
            color = default;
            thickness = 0;
            return false;
        }

        if (Selected is StrokeMarkup markup)
        {
            color = markup.Color;
            thickness = markup.Thickness;
            return true;
        }

        color = defaults.Color;
        thickness = defaults.Thickness;
        return true;
    }

    public void PointerDown(Point point)
    {
        if (_move.Active)
        {
            _move.End();
        }

        var hit = _layer.HitTest(point);
        if (hit is not null)
        {
            _selection.Select(hit, Adorners);
            NotifySelection();
            if (!hit.HitsHandle(point))
            {
                _move.Begin(hit, point);
            }

            return;
        }

        _selection.Clear(Adorners);
        NotifySelection();
        _tool?.PointerDown(point);
    }

    public void PointerMove(Point point)
    {
        if (_move.Active)
        {
            _move.Move(point);
            _selection.Show(Adorners);
            return;
        }

        _tool?.PointerMove(point);
    }

    public void PointerUp(Point point)
    {
        if (_move.Active)
        {
            _move.Move(point);
            _move.End();
            _selection.Show(Adorners);
            return;
        }

        _tool?.PointerUp(point);
    }

    private void NotifySelection()
    {
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTransform()
    {
        if (_zoom == 1d && _panX == 0d && _panY == 0d)
        {
            Transform = Transform.Identity;
            return;
        }

        var group = new TransformGroup();
        group.Children.Add(new ScaleTransform(_zoom, _zoom));
        group.Children.Add(new TranslateTransform(_panX, _panY));
        Transform = group;
    }

    private static DrawingVisual Host(DrawingGroup group)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawDrawing(group);
        return visual;
    }
}
