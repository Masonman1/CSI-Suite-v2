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
    private TextBoxMarkup? _editing;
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

    public event EventHandler? EditChanged;

    public IMarkup? Selected => _selection.Selected;

    public bool IsEditing => _editing is not null;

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

        EndEdit(commit: false, text: null, showAdorners: false);
        _tool = tool;
        _selection.Clear(Adorners);
        using (Overlay.Open())
        {
        }

        NotifySelection();
    }

    public void UpdateText(TextBoxMarkup markup, double fontSize, Color color)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.Apply(fontSize, color);
        _layer.Rebuild();
        if (!IsEditing)
        {
            _selection.Show(Adorners);
        }
    }

    public bool TryDisplayedText(SurfaceToolDefaults defaults, out double fontSize, out Color color)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        if (!defaults.ShowsText)
        {
            fontSize = 0;
            color = default;
            return false;
        }

        if (Selected is TextBoxMarkup markup)
        {
            fontSize = markup.FontSize;
            color = markup.Color;
            return true;
        }

        fontSize = defaults.FontSize;
        color = defaults.Color;
        return true;
    }

    public bool TryEditPlacement(out TextPlacement placement)
    {
        if (_editing is not TextBoxMarkup markup)
        {
            placement = default;
            return false;
        }

        placement = markup.Placement();
        return true;
    }

    public bool TryBeginEdit(Point point)
    {
        if (_editing is not null)
        {
            return false;
        }

        if (Selected is TextBoxMarkup markup && markup.HitTest(point))
        {
            BeginEdit(markup);
            return true;
        }

        return false;
    }

    public void CommitEdit(string text)
    {
        EndEdit(commit: true, text, showAdorners: true);
    }

    public void CancelEdit()
    {
        EndEdit(commit: false, text: null, showAdorners: true);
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
        if (IsEditing)
        {
            CancelEdit();
        }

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

        var count = _layer.Items.Count;
        _tool?.PointerUp(point);
        if (_layer.Items.Count == count + 1 && _layer.Items[^1] is TextBoxMarkup created)
        {
            BeginEdit(created);
        }
    }

    private void BeginEdit(TextBoxMarkup markup)
    {
        _selection.Select(markup, Adorners);
        _editing = markup;
        markup.BeginEdit();
        using (Adorners.Open())
        {
        }

        EditChanged?.Invoke(this, EventArgs.Empty);
        NotifySelection();
    }

    private void EndEdit(bool commit, string? text, bool showAdorners)
    {
        if (_editing is not TextBoxMarkup markup)
        {
            return;
        }

        if (commit)
        {
            markup.Commit(text ?? string.Empty);
        }
        else
        {
            markup.Cancel();
        }

        _editing = null;
        _layer.Rebuild();
        if (showAdorners)
        {
            _selection.Show(Adorners);
        }

        EditChanged?.Invoke(this, EventArgs.Empty);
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
