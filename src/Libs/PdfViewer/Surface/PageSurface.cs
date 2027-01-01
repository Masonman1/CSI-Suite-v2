using System.Windows;
using System.Windows.Media;
using PdfLibrary.Document;
using PdfLibrary.Rendering.Wpf;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern page surface owner.")]
internal sealed class PageSurface
{
    private readonly ContainerVisual _visual = new();
    private readonly MarkupLayer _layer;
    private readonly SurfaceSelection _selection = new();
    private readonly MarkupMove _move;
    private readonly HandleDrag _handleDrag;
    private ISurfaceTool? _tool;
    private ITextEdit? _editing;
    private CalloutMarkup? _tipCallout;
    private int _tipIndex = -1;
    private CalloutMarkup? _menuCallout;
    private int _menuLeader = -1;
    private TextBoxMarkup? _menuText;
    private CalloutMarkup? _leaderCallout;
    private bool _addingLeader;
    private double _zoom = 1;
    private double _panX;
    private double _panY;
    private double _scale;
    private double _dpi;
    private bool _bitmap;
    private bool _rendered;

    public PageSurface(MarkupLayer? layer = null)
    {
        _layer = layer ?? new MarkupLayer();
        Content = new DrawingGroup();
        Overlay = new DrawingGroup();
        BandPreview = new DrawingGroup();
        Adorners = new DrawingGroup();
        _move = new MarkupMove(_layer, Overlay);
        _handleDrag = new HandleDrag(_layer);
        _visual.Children.Add(Host(Content));
        _visual.Children.Add(Host(Overlay));
        _visual.Children.Add(Host(Adorners));
        _visual.Transform = Transform.Identity;
    }

    public DrawingGroup Content { get; }

    public bool IsRendered => _rendered;

    internal bool IsBitmap => _bitmap;

    internal double Scale => _scale;

    internal double Dpi => _dpi;

    public event EventHandler? Rendered;

    internal DrawingGroup Highlights => _layer.Highlights;

    internal DrawingGroup Marks => _layer.Marks;

    internal MarkupLayer Layer => _layer;

    public DrawingGroup Overlay { get; }

    internal DrawingGroup BandPreview { get; }

    public DrawingGroup Adorners { get; }

    public event EventHandler? SelectionChanged;

    public event EventHandler? EditChanged;

    public IMarkup? Selected => _selection.Selected;

    public bool IsEditing => _editing is not null;

    internal bool IsTypewriterEdit => _editing is TypewriterMarkup;

    internal bool IsBoxedEdit => _editing is TextBoxMarkup or CalloutMarkup;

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

    public static Drawing RenderDrawing(PdfPage page, double scale)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (scale <= 0 || !double.IsFinite(scale))
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        var drawing = page.RenderToDrawing(scale);
        if (drawing.CanFreeze)
        {
            drawing.Freeze();
        }

        return drawing;
    }

    internal Size Size { get; private set; }

    internal void UseSize(Size size)
    {
        if (_rendered)
        {
            return;
        }

        if (size.Width <= 0 || size.Height <= 0 || !double.IsFinite(size.Width) || !double.IsFinite(size.Height))
        {
            return;
        }

        Size = size;
    }

    public void Apply(Drawing drawing, double scale, Size size, double dpi = 0)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        using (var context = Content.Open())
        {
            context.DrawDrawing(drawing);
        }

        Size = size;
        _scale = scale;
        _dpi = dpi;
        _bitmap = drawing is ImageDrawing;
        _rendered = true;
        Rendered?.Invoke(this, EventArgs.Empty);
    }

    public void Abandon()
    {
        using (Content.Open())
        {
        }

        Size = default;
        _scale = 0;
        _dpi = 0;
        _bitmap = false;
        _rendered = false;
    }

    public void Attach(ISurfaceTool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);
        if (_move.Active)
        {
            _move.End();
        }

        if (_tipCallout is not null)
        {
            _tipCallout = null;
            _tipIndex = -1;
            _layer.Rebuild();
        }

        _handleDrag.Cancel();

        _addingLeader = false;
        _leaderCallout = null;
        var editing = _editing;
        EndEdit(commit: false, text: null, showAdorners: false);
        FinishTypewriter(editing, commit: false);
        Stop();
        _tool = tool;
        _tool.Committed += OnCommitted;

        ClearSelection();
        SurfaceTool.ClearPreview(Overlay);
        SurfaceTool.ClearPreview(BandPreview);
        ToolChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (_tool is not null)
        {
            _tool.Committed -= OnCommitted;
        }

        _tool?.Cancel();
        _tool = null;
        ToolChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        _selection.Clear(Adorners);
        NotifySelection();
    }

    public void UpdateText(ITextEdit markup, double fontSize, Color color)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.Apply(fontSize, color);
        RefreshMarkup();
    }

    public void UpdateTextStyle(
        ITextEdit markup,
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyStyle(bold, italic, underline, horizontalAlignment, verticalAlignment);
        RefreshMarkup();
    }

    public void UpdateTextBoxThickness(TextBoxMarkup markup, double thickness)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyThickness(thickness);
        RefreshMarkup();
    }

    public void UpdateTextBoxBorder(TextBoxMarkup markup, Color border)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyBorder(border);
        RefreshMarkup();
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

        if (Selected is ITextEdit markup)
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
        if (_editing is not ITextEdit markup)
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

        if ((_tool is CloudTool || _tool is CropTool) && Pending)
        {
            return false;
        }

        if (Selected is ITextEdit markup && markup.HitTest(point))
        {
            BeginEdit(markup);
            return true;
        }

        return false;
    }

    public void CommitEdit(string text)
    {
        var editing = _editing;
        EndEdit(commit: true, text, showAdorners: true);
        FinishTypewriter(editing, commit: true);
        FinishBoxedText(editing);
    }

    public void CancelEdit()
    {
        var editing = _editing;
        EndEdit(commit: false, text: null, showAdorners: true);
        FinishTypewriter(editing, commit: false);
    }

    public void UpdateHighlight(HighlightMarkup markup, Color color)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyColor(color);
        _layer.Rebuild();
        if (!IsEditing)
        {
            _selection.Show(Adorners);
        }
    }

    public void UpdateHighlightOpacity(HighlightMarkup markup, double opacity)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyOpacity(opacity);
        RefreshMarkup();
    }

    public bool TryDisplayedHighlight(SurfaceToolDefaults defaults, out Color color, out double opacity)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        if (!defaults.ShowsHighlight)
        {
            color = default;
            opacity = 0;
            return false;
        }

        if (Selected is HighlightMarkup markup)
        {
            color = markup.Color;
            opacity = markup.Opacity;
            return true;
        }

        color = defaults.Color;
        opacity = defaults.HighlightOpacity;
        return true;
    }

    public bool DeleteSelected()
    {
        if (_editing is not null || Selected is not IMarkup selected)
        {
            return false;
        }

        if (_move.Active)
        {
            _move.End();
        }

        if (!_layer.Remove(selected))
        {
            return false;
        }

        ClearSelection();
        return true;
    }

    public void UpdateStroke(StrokeMarkup markup, Color color, double thickness)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyStroke(color, thickness);
        _layer.Rebuild();
        _selection.Show(Adorners);
    }

    public void UpdateFill(IFilledMarkup markup, Color fill, double fillOpacity)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyFill(fill, fillOpacity);
        RefreshMarkup();
    }

    public void UpdateScallop(CloudMarkup markup, double scallop)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyScallop(scallop);
        RefreshMarkup();
    }

    public void UpdateArrowSize(ArrowMarkup markup, double arrowSize)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyArrowSize(arrowSize);
        RefreshMarkup();
    }

    public void UpdateInvert(CloudMarkup markup, bool invert)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyInvert(invert);
        RefreshMarkup();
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

    public bool TryDisplayedCallout(SurfaceToolDefaults defaults, out double fontSize, out SurfaceCallout callout)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        if (!defaults.ShowsCallout)
        {
            fontSize = 0;
            callout = default;
            return false;
        }

        if (Selected is CalloutMarkup markup)
        {
            fontSize = markup.FontSize;
            callout = markup.Appearance;
            return true;
        }

        fontSize = defaults.FontSize;
        callout = defaults.Callout;
        return true;
    }

    public void UpdateCallout(CalloutMarkup markup, SurfaceCallout appearance)
    {
        ArgumentNullException.ThrowIfNull(markup);
        markup.ApplyAppearance(appearance);
        RefreshMarkup();
    }

    public bool TryPrepareCalloutMenu(Point point, out bool deleteLeader, out bool deleteEnabled)
    {
        deleteLeader = false;
        deleteEnabled = false;
        _menuCallout = null;
        _menuLeader = -1;
        _menuText = null;
        _addingLeader = false;
        if (_layer.HitTest(point) is not CalloutMarkup callout)
        {
            return false;
        }

        _selection.Select(callout, Adorners);
        NotifySelection();
        _menuCallout = callout;
        if (!callout.Box.Contains(point) && LeaderAt(callout, point, out var index))
        {
            _menuLeader = index;
            deleteLeader = true;
            deleteEnabled = callout.LeaderCount > 1;
        }

        return true;
    }

    public bool TryPrepareTextBoxMenu(Point point)
    {
        _menuCallout = null;
        _menuLeader = -1;
        _menuText = null;
        _addingLeader = false;
        if (_layer.HitTest(point) is not TextBoxMarkup box)
        {
            return false;
        }

        _selection.Select(box, Adorners);
        NotifySelection();
        _menuText = box;
        return true;
    }

    public bool FitPreparedBox(double pixelsPerDip = 1)
    {
        if (_menuCallout is not null && _menuLeader < 0)
        {
            _menuCallout.FitToText(pixelsPerDip);
            RefreshMarkup();
            return true;
        }

        if (_menuText is not null)
        {
            _menuText.FitToText(pixelsPerDip);
            RefreshMarkup();
            return true;
        }

        return false;
    }

    public void BeginAddLeader()
    {
        if ((_menuCallout ?? Selected) is not CalloutMarkup callout)
        {
            return;
        }

        _leaderCallout = callout;
        _addingLeader = true;
    }

    public bool DeletePreparedLeader()
    {
        if (_menuCallout is null || !_menuCallout.DeleteLeader(_menuLeader))
        {
            return false;
        }

        _layer.Rebuild();
        _selection.Show(Adorners);
        return true;
    }

    internal event EventHandler? ToolChanged;

    internal ISurfaceTool? Tool => _tool;

    internal bool Pending => _tool?.Pending == true;

    internal bool CanFinish => _tool?.CanFinish == true;

    public bool Cancel()
    {
        _handleDrag.Cancel();
        if (_move.Active)
        {
            _move.End();
        }

        if (_tipCallout is not null)
        {
            EndTip();
        }

        if (_tool is null)
        {
            return false;
        }

        var pending = _tool.Pending;
        _tool.Cancel();
        if (pending && IsEditing && _editing is TypewriterMarkup)
        {
            CancelEdit();
        }

        return pending;
    }

    internal bool DoubleClick(Point point)
    {
        return _tool?.DoubleClick(point) == true;
    }

    internal bool Finish()
    {
        return _tool?.Finish() == true;
    }

    public void PointerDown(Point point)
    {
        if (IsEditing && _tool is not TypewriterTool)
        {
            CancelEdit();
        }

        if (_move.Active)
        {
            _move.End();
        }

        if (_handleDrag.Active)
        {
            _handleDrag.Cancel();
        }

        if (_tipCallout is not null)
        {
            EndTip();
        }

        if (_tool is TypewriterTool)
        {
            ClearSelection();
            _tool.PointerDown(point);
            BeginTypewriter();
            return;
        }

        if (Pending)
        {
            if (TryBeginAdjust(point))
            {
                return;
            }

            _tool?.PointerDown(point);
            return;
        }

        if (TryAddLeader(point))
        {
            return;
        }

        if (SelectsMarkup() && TrySelectHit(point))
        {
            return;
        }

        ClearSelection();
        _tool?.PointerDown(point);
    }

    private bool TryAddLeader(Point point)
    {
        if (!_addingLeader || _leaderCallout is not CalloutMarkup callout)
        {
            return false;
        }

        callout.AddLeader(point);
        _addingLeader = false;
        _leaderCallout = null;
        _layer.Rebuild();
        _selection.Select(callout, Adorners);
        NotifySelection();
        return true;
    }

    private bool TrySelectHit(Point point)
    {
        var hit = _layer.HitTest(point);
        if (hit is null)
        {
            return false;
        }

        _selection.Select(hit, Adorners);
        NotifySelection();
        if (hit is CalloutMarkup target && target.TryTipHandle(point, out var index))
        {
            _tipCallout = target;
            _tipIndex = index;
            return true;
        }

        if (_handleDrag.Begin(hit, point))
        {
            return true;
        }

        if (hit is not HighlightMarkup && hit is not StrikeThroughMarkup && !hit.HitsHandle(point))
        {
            _move.Begin(hit, point);
        }

        return true;
    }

    private bool SelectsMarkup()
    {
        return _tool is null || _tool is SurfacePointerTool;
    }

    public void PointerMove(Point point)
    {
        if (_tipCallout is not null)
        {
            _tipCallout.MoveTip(_tipIndex, point);
            ShowTip();
            _selection.Show(Adorners);
            return;
        }

        if (_handleDrag.Active)
        {
            _handleDrag.Move(point);
            ShowHandles();
            ApplyAdjusted();
            return;
        }

        if (_move.Active)
        {
            _move.Move(point);
            _selection.Show(Adorners);
            ApplyAdjusted();
            return;
        }

        _tool?.PointerMove(point);
    }

    public void PointerUp(Point point)
    {
        if (_tipCallout is not null)
        {
            _tipCallout.MoveTip(_tipIndex, point);
            EndTip();
            return;
        }

        if (_handleDrag.Active)
        {
            _handleDrag.Move(point);
            NotifyDrag(_handleDrag.Item);
            _handleDrag.End();
            ShowHandles();
            ApplyAdjusted();
            return;
        }

        if (_move.Active)
        {
            _move.Move(point);
            NotifyDrag(_move.Item);
            _move.End();
            _selection.Show(Adorners);
            ApplyAdjusted();
            return;
        }

        _tool?.PointerUp(point);
    }

    private bool TryBeginAdjust(Point point)
    {
        if (_tool?.Adjustable is not IMarkup box || !box.HitTest(point))
        {
            return false;
        }

        if (_handleDrag.Begin(box, point))
        {
            return true;
        }

        if (!box.HitsHandle(point))
        {
            _move.Begin(box, point);
        }

        return true;
    }

    private void ApplyAdjusted()
    {
        _tool?.Adjusted();
    }

    private void NotifyDrag(IMarkup? dragged)
    {
        if (dragged is not null && ReferenceEquals(dragged, _tool?.Adjustable))
        {
            return;
        }

        _layer.Notify();
    }

    private void BeginEdit(ITextEdit markup)
    {
        _selection.Select(markup, Adorners);
        _editing = markup;
        markup.BeginEdit();
        SurfaceTool.ClearPreview(Adorners);
        _layer.Rebuild();

        EditChanged?.Invoke(this, EventArgs.Empty);
        NotifySelection();
    }

    private void EndEdit(bool commit, string? text, bool showAdorners)
    {
        if (_editing is not ITextEdit markup)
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
        if (commit)
        {
            _layer.Notify();
        }

        if (showAdorners)
        {
            _selection.Show(Adorners);
        }

        EditChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EndTip()
    {
        _tipCallout = null;
        _tipIndex = -1;
        SurfaceTool.ClearPreview(Overlay);

        _layer.Rebuild();
        _layer.Notify();
        if (!IsEditing)
        {
            _selection.Show(Adorners);
        }
    }

    private void ShowTip()
    {
        if (_tipCallout is null)
        {
            return;
        }

        using var context = Overlay.Open();
        _tipCallout.Draw(context);
    }

    private void ShowHandles()
    {
        if (!IsEditing)
        {
            _selection.Show(Adorners);
        }
    }

    private void RefreshMarkup()
    {
        _layer.Rebuild();
        _layer.Notify();
        ShowHandles();
        if (IsEditing)
        {
            EditChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static bool LeaderAt(CalloutMarkup callout, Point point, out int index)
    {
        if (callout.TryTipHandle(point, out index))
        {
            return true;
        }

        return callout.HitsLeader(point, out index);
    }

    private void OnCommitted(IMarkup markup)
    {
        _selection.Select(markup, Adorners);
        NotifySelection();
        if (markup is ITextEdit created && markup is not TypewriterMarkup)
        {
            BeginEdit(created);
        }
    }

    private void BeginTypewriter()
    {
        if (_tool is TypewriterTool typewriter && typewriter.Draft is TypewriterMarkup draft && !IsEditing)
        {
            BeginEdit(draft);
        }
    }

    private void FinishTypewriter(ITextEdit? editing, bool commit)
    {
        if (_tool is not TypewriterTool typewriter || editing is not TypewriterMarkup markup)
        {
            return;
        }

        if (commit)
        {
            typewriter.Complete(markup);
            if (!_layer.Items.Contains(markup))
            {
                ClearSelection();
            }

            return;
        }

        typewriter.Discard();
        if (ReferenceEquals(Selected, markup))
        {
            ClearSelection();
        }
    }

    private void FinishBoxedText(ITextEdit? editing)
    {
        if (!TryEmptyBoxed(editing, out var markup))
        {
            return;
        }

        if (_layer.Remove(markup) && ReferenceEquals(Selected, markup))
        {
            ClearSelection();
        }
    }

    private static bool TryEmptyBoxed(ITextEdit? editing, out IMarkup markup)
    {
        if (editing is TextBoxMarkup box && string.IsNullOrWhiteSpace(box.Text))
        {
            markup = box;
            return true;
        }

        if (editing is CalloutMarkup callout && string.IsNullOrWhiteSpace(callout.Text))
        {
            markup = callout;
            return true;
        }

        markup = null!;
        return false;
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
