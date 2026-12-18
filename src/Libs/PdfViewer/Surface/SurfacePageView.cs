using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace PdfViewer;

public sealed class SurfacePageView : FrameworkElement
{
    private const double MinZoom = 0.25;
    private const double MaxZoom = 8;
    private const double WheelFactor = 1.1;

    private readonly VisualCollection _children;
    private readonly ContainerVisual _root = new();
    private readonly DrawingVisual _content = new();
    private readonly DrawingVisual _markup = new();
    private readonly DrawingVisual _overlay = new();
    private readonly DrawingVisual _adorners = new();
    private PageSurface? _page;
    private Point _panStart;
    private double _panX;
    private double _panY;
    private MouseButton _panButton;
    private bool _panning;
    private bool _drawing;
    private bool _space;
    private bool _hand;
    private bool _select;
    private bool _suppressDraw;
    private TextEditAdorner? _adorner;

    public event EventHandler? SelectionChanged;

    internal event EventHandler? TransformChanged;

    public SurfacePageView()
    {
        Unloaded += OnUnloaded;
        _children = new VisualCollection(this);
        _root.Children.Add(_content);
        _root.Children.Add(_markup);
        _root.Children.Add(_overlay);
        _root.Children.Add(_adorners);
        _children.Add(_root);
        Focusable = true;
        ClipToBounds = true;
        MouseLeftButtonDown += OnLeftButtonDown;
        MouseLeftButtonUp += OnLeftButtonUp;
        MouseRightButtonDown += OnRightButtonDown;
        MouseDown += OnMouseDown;
        MouseUp += OnMouseUp;
        MouseMove += OnMouseMove;
        PreviewMouseWheel += OnPreviewMouseWheel;
        LostMouseCapture += OnLostMouseCapture;
    }

    internal bool IsEditing => _page?.IsEditing == true;

    internal void Show(PageSurface page)
    {
        ArgumentNullException.ThrowIfNull(page);
        EndInput();
        DetachPage();
        _page = page;
        _page.SelectionChanged += OnPageSelectionChanged;
        _page.EditChanged += OnEditChanged;
        Draw(_content, page.Content);
        Draw(_markup, page.Markup);
        Draw(_overlay, page.Overlay);
        Draw(_adorners, page.Adorners);
        ApplyTransform();
        UpdateCursor();
    }

    internal void SetSpace(bool down)
    {
        _space = down;
        UpdateCursor();
    }

    internal void SetHand(bool hand)
    {
        _hand = hand;
        UpdateCursor();
    }

    internal void SetSelect(bool select)
    {
        _select = select;
        UpdateCursor();
    }

    internal void ZoomIn()
    {
        ZoomAt(ViewCenter(), WheelFactor);
    }

    internal void ZoomOut()
    {
        ZoomAt(ViewCenter(), 1d / WheelFactor);
    }

    internal void FitWidth()
    {
        if (_page is null)
        {
            return;
        }

        var width = _page.Content.Bounds.Width;
        var view = RenderSize.Width;
        if (width <= 0 || view <= 0 || !double.IsFinite(width) || !double.IsFinite(view))
        {
            return;
        }

        _page.SetZoom(Math.Clamp(view / width, MinZoom, MaxZoom));
        _page.Pan(0, 0);
        ApplyTransform();
    }

    protected override int VisualChildrenCount => _children.Count;

    protected override Visual GetVisualChild(int index) => _children[index];

    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
    }

    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        var point = hitTestParameters.HitPoint;
        if (point.X >= 0 && point.Y >= 0 && point.X <= RenderSize.Width && point.Y <= RenderSize.Height)
        {
            return new PointHitTestResult(this, point);
        }

        return base.HitTestCore(hitTestParameters);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Unloaded -= OnUnloaded;
        DetachPage();
    }

    private void DetachPage()
    {
        if (_page is null)
        {
            return;
        }

        _page.SelectionChanged -= OnPageSelectionChanged;
        _page.EditChanged -= OnEditChanged;
        CloseEditor();
        if (_page.IsEditing)
        {
            _page.CancelEdit();
        }
    }

    private void OnEditChanged(object? sender, EventArgs e)
    {
        SyncEditor();
    }

    private void OnPageSelectionChanged(object? sender, EventArgs e)
    {
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is null)
        {
            return;
        }

        if (_adorner is not null)
        {
            _adorner.Commit();
        }

        if (_suppressDraw)
        {
            _suppressDraw = false;
            Focus();
            e.Handled = true;
            return;
        }

        Focus();
        var point = e.GetPosition(this);
        if (e.ClickCount > 1 && _page.TryBeginEdit(ToPage(point)))
        {
            e.Handled = true;
            return;
        }

        if (_space || _hand)
        {
            BeginPan(point, MouseButton.Left);
        }
        else
        {
            BeginDraw(point);
        }

        e.Handled = true;
    }

    private void OnLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_panning && _panButton == MouseButton.Left)
        {
            EndPan();
            e.Handled = true;
            return;
        }

        if (!_drawing)
        {
            return;
        }

        EndDraw(e.GetPosition(this));
        e.Handled = true;
    }

    private void OnRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is null || _drawing || _panning)
        {
            return;
        }

        if (_adorner is not null)
        {
            _adorner.Commit();
        }

        Focus();
        var point = ToPage(e.GetPosition(this));
        if (_page.TryPrepareCalloutMenu(point, out var deleteLeader, out var deleteEnabled))
        {
            var menu = new ContextMenu
            {
                PlacementTarget = this,
                Placement = PlacementMode.MousePoint
            };
            if (deleteLeader)
            {
                var delete = new MenuItem
                {
                    Header = "Delete leader",
                    IsEnabled = deleteEnabled
                };
                delete.Click += (_, _) => _page.DeletePreparedLeader();
                menu.Items.Add(delete);
            }
            else
            {
                var add = new MenuItem { Header = "Add leader" };
                add.Click += (_, _) => _page.BeginAddLeader();
                menu.Items.Add(add);
                menu.Items.Add(FitItem());
            }

            OpenMenu(menu);
            e.Handled = true;
            return;
        }

        if (!_page.TryPrepareTextBoxMenu(point))
        {
            return;
        }

        var textMenu = new ContextMenu
        {
            PlacementTarget = this,
            Placement = PlacementMode.MousePoint
        };
        textMenu.Items.Add(FitItem());
        OpenMenu(textMenu);
        e.Handled = true;
    }

    private MenuItem FitItem()
    {
        var fit = new MenuItem { Header = "Fit box to text" };
        fit.Click += (_, _) => _page?.FitPreparedBox(PixelsPerDip());
        return fit;
    }

    private void OpenMenu(ContextMenu menu)
    {
        ContextMenu = menu;
        menu.IsOpen = true;
    }

    private double PixelsPerDip()
    {
        var dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        return dip > 0 && double.IsFinite(dip) ? dip : 1;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is null || e.ChangedButton != MouseButton.Middle)
        {
            return;
        }

        Focus();
        BeginPan(e.GetPosition(this), MouseButton.Middle);
        e.Handled = true;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || !_panning || _panButton != MouseButton.Middle)
        {
            return;
        }

        EndPan();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_page is null)
        {
            return;
        }

        var point = e.GetPosition(this);
        if (_panning)
        {
            ContinuePan(point);
            return;
        }

        if (_drawing)
        {
            _page.PointerMove(ToPage(point));
        }
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_page is null || e.Delta == 0)
        {
            return;
        }

        e.Handled = true;
        ZoomAt(e.GetPosition(this), e.Delta > 0 ? WheelFactor : 1d / WheelFactor);
    }

    private void ZoomAt(Point cursor, double factor)
    {
        if (_page is null || factor <= 0 || !double.IsFinite(factor))
        {
            return;
        }

        var matrix = _page.Transform.Value;
        var zoom = matrix.M11;
        if (zoom <= 0 || !double.IsFinite(zoom))
        {
            return;
        }

        var next = Math.Clamp(zoom * factor, MinZoom, MaxZoom);
        if (next == zoom)
        {
            return;
        }

        var pageX = (cursor.X - matrix.OffsetX) / zoom;
        var pageY = (cursor.Y - matrix.OffsetY) / zoom;
        _page.SetZoom(next);
        _page.Pan(cursor.X - (pageX * next), cursor.Y - (pageY * next));
        ApplyTransform();
    }

    private Point ViewCenter()
    {
        return new Point(RenderSize.Width / 2, RenderSize.Height / 2);
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var drawing = _drawing;
        _panning = false;
        _drawing = false;
        if (!drawing || _page is null)
        {
            UpdateCursor();
            return;
        }

        _page.PointerUp(ToPage(e.GetPosition(this)));
        UpdateCursor();
    }

    private void BeginPan(Point viewPoint, MouseButton button)
    {
        if (_page is null)
        {
            return;
        }

        var matrix = _page.Transform.Value;
        _panning = true;
        _panButton = button;
        _panStart = viewPoint;
        _panX = matrix.OffsetX;
        _panY = matrix.OffsetY;
        UpdateCursor();
        CaptureMouse();
    }

    private void ContinuePan(Point viewPoint)
    {
        if (_page is null)
        {
            return;
        }

        var delta = viewPoint - _panStart;
        _page.Pan(_panX + delta.X, _panY + delta.Y);
        ApplyTransform();
    }

    private void EndPan()
    {
        _panning = false;
        UpdateCursor();
        ReleaseCapture();
    }

    private void BeginDraw(Point viewPoint)
    {
        if (_page is null)
        {
            return;
        }

        _drawing = true;
        _page.PointerDown(ToPage(viewPoint));
        CaptureMouse();
    }

    private void EndDraw(Point viewPoint)
    {
        _drawing = false;
        if (_page is not null)
        {
            _page.PointerUp(ToPage(viewPoint));
        }

        ReleaseCapture();
    }

    private void EndInput()
    {
        _panning = false;
        _drawing = false;
        ReleaseCapture();
        UpdateCursor();
    }

    private void ReleaseCapture()
    {
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }
    }

    private Point ToPage(Point viewPoint)
    {
        var inverse = _page?.Transform.Inverse;
        return inverse is null ? viewPoint : inverse.Transform(viewPoint);
    }

    private void ApplyTransform()
    {
        if (_page is null)
        {
            return;
        }

        _root.Transform = (Transform)_page.Transform.Clone();
        if (_adorner is not null && _page.TryEditPlacement(out var placement))
        {
            _adorner.Move(ViewBounds(placement.Bounds), Zoom());
        }

        TransformChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncEditor()
    {
        if (_page is null || !_page.TryEditPlacement(out var placement))
        {
            CloseEditor();
            return;
        }

        var layer = AdornerLayer.GetAdornerLayer(this);
        if (layer is null)
        {
            return;
        }

        if (_adorner is null)
        {
            _adorner = new TextEditAdorner(this, placement, CommitEditor, CancelEditor);
            layer.Add(_adorner);
            _adorner.Move(ViewBounds(placement.Bounds), Zoom());
            _adorner.FocusEditor();
            return;
        }

        _adorner.Move(ViewBounds(placement.Bounds), Zoom());
    }

    private void CloseEditor()
    {
        if (_adorner is null)
        {
            return;
        }

        var adorner = _adorner;
        _adorner = null;
        adorner.Close();
        AdornerLayer.GetAdornerLayer(this)?.Remove(adorner);
    }

    private void CommitEditor(string text)
    {
        if (Mouse.LeftButton == MouseButtonState.Pressed)
        {
            _suppressDraw = true;
            Dispatcher.BeginInvoke(() => _suppressDraw = false, DispatcherPriority.Input);
        }

        _page?.CommitEdit(text);
    }

    private void CancelEditor()
    {
        _page?.CancelEdit();
    }

    private Rect ViewBounds(Rect pageBounds)
    {
        var transform = _page?.Transform ?? Transform.Identity;
        return new Rect(transform.Transform(pageBounds.TopLeft), transform.Transform(pageBounds.BottomRight));
    }

    internal double Zoom()
    {
        var scale = _page?.Transform.Value.M11 ?? 1;
        return scale > 0 && double.IsFinite(scale) ? scale : 1;
    }

    private void UpdateCursor()
    {
        if (_page is null)
        {
            Cursor = null;
            return;
        }

        if (_space || _hand || _panning)
        {
            Cursor = Cursors.Hand;
            return;
        }

        Cursor = _select ? Cursors.Arrow : Cursors.Cross;
    }

    private static void Draw(DrawingVisual visual, DrawingGroup group)
    {
        using var context = visual.RenderOpen();
        context.DrawDrawing(group);
    }
}
