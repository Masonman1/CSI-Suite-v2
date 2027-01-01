using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern page view owner.")]
public sealed class SurfacePageView : FrameworkElement
{
    private const double MinZoom = 0.25;
    private const double MaxZoom = 8;
    private const double WheelFactor = 1.1;

    private readonly VisualCollection _children;
    private readonly ContainerVisual _root = new();
    private readonly DrawingVisual _content = new();
    private readonly DrawingVisual _highlight = new();
    private readonly DrawingVisual _bandPreview = new();
    private readonly DrawingVisual _text = new();
    private readonly DrawingVisual _markup = new();
    private readonly DrawingVisual _overlay = new();
    private readonly DrawingVisual _adorners = new();
    private readonly DrawingVisual _selection = new();
    private readonly DrawingVisual _chrome = new();
    private PageSurface? _page;
    private Point _panStart;
    private Point _textOrigin;
    private Point _zoomOrigin;
    private double _zoom = 1;
    private double _panX;
    private double _panY;
    private double _originX;
    private double _originY;
    private MouseButton _panButton;
    private bool _panning;
    private bool _panMoved;
    private bool _drawing;
    private bool _space;
    private bool _hand;
    private bool _select;
    private bool _textSelect;
    private bool _zoomTool;
    private ModifierKeys _zoomModifiers;
    private Window? _zoomKeys;
    private bool _draggingText;
    private bool _zoomDragging;
    private bool _suppressDraw;
    private IReadOnlyList<PageFragment> _fragments = [];
    private string _selectedText = string.Empty;
    private TextEditAdorner? _adorner;

    public event EventHandler? SelectionChanged;

    internal event EventHandler? ViewChanged;

    internal event EventHandler? DrawCaptureLost;

    internal event EventHandler? EditorEscape;

    public SurfacePageView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        LostKeyboardFocus += OnZoomFocusLost;
        _children = new VisualCollection(this);
        _root.Children.Add(_content);
        _root.Children.Add(_highlight);
        _root.Children.Add(_bandPreview);
        _root.Children.Add(_text);
        _root.Children.Add(_markup);
        _root.Children.Add(_overlay);
        _root.Children.Add(_adorners);
        _root.Children.Add(_selection);
        _children.Add(_root);
        _children.Add(_chrome);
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

    internal void CommitOpenEditor()
    {
        if (_adorner is not null && (_page?.IsTypewriterEdit == true || _page?.IsBoxedEdit == true))
        {
            _adorner.Commit();
        }
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    internal CacheMode? ContentCache()
    {
        return _content.CacheMode;
    }

    internal void Clear()
    {
        EndInput();
        DetachPage();
        _page = null;
        ClearDrawings();
        ClearSelection();
        ClearBand();
    }

    internal void Show(PageSurface page)
    {
        ArgumentNullException.ThrowIfNull(page);
        EndInput();
        DetachPage();
        _page = page;
        _page.SelectionChanged += OnPageSelectionChanged;
        _page.EditChanged += OnEditChanged;
        _page.Rendered += OnPageRendered;
        _page.ToolChanged += OnToolChanged;
        DrawPage();
        ClearSelection();
        ClearBand();
        Capture();
        ApplyTransform();
        UpdateCursor();
    }

    internal string SelectedText => _selectedText;

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    internal (double Zoom, double PanX, double PanY) Camera()
    {
        return (_zoom, _panX, _panY);
    }

    internal Point Center()
    {
        var zoom = Zoom();
        return new Point(
            ((RenderSize.Width / 2) - _panX) / zoom,
            ((RenderSize.Height / 2) - _panY) / zoom);
    }

    internal void PlaceCenter(double scale, Point center)
    {
        var zoom = ClampZoom(scale);
        ApplyCamera(
            zoom,
            (RenderSize.Width / 2) - (center.X * zoom),
            (RenderSize.Height / 2) - (center.Y * zoom),
            notify: false);
    }

    internal void SetFragments(IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        _fragments = fragments;
        DrawPage();
    }

    internal static double ClampZoom(double zoom)
    {
        return Math.Clamp(zoom, MinZoom, MaxZoom);
    }

    internal static double WheelZoom(int delta)
    {
        return delta > 0 ? WheelFactor : 1d / WheelFactor;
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

    internal void SetTextSelect(bool select)
    {
        _textSelect = select;
        if (!select)
        {
            ClearSelection();
        }

        UpdateCursor();
    }

    internal void SetZoomTool(bool zoom)
    {
        _zoomTool = zoom;
        if (zoom)
        {
            _zoomModifiers = Keyboard.Modifiers;
        }
        else
        {
            ClearBand();
            ClearZoomModifiers();
        }

        UpdateCursor();
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    internal void ZoomIn()
    {
        ZoomAt(ViewCenter(), WheelFactor);
    }

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "test seam (SurfaceTests).")]
    internal void ZoomOut()
    {
        ZoomAt(ViewCenter(), 1d / WheelFactor);
    }

    internal void ApplyCamera(double zoom, double panX, double panY, bool notify)
    {
        _zoom = zoom;
        _panX = panX;
        _panY = panY;
        ApplyTransform();
        if (notify)
        {
            Notify();
        }
    }

    internal void Press(Point viewPoint, int clicks)
    {
        if (_page is null)
        {
            return;
        }

        if (_adorner is not null)
        {
            var boxed = _page.IsBoxedEdit;
            _adorner.Commit();
            if (boxed)
            {
                Focus();
                return;
            }
        }

        if (_suppressDraw)
        {
            _suppressDraw = false;
            Focus();
            return;
        }

        Focus();
        if (clicks > 1 && _page.TryBeginEdit(ToPage(viewPoint)))
        {
            return;
        }

        if (clicks > 1 && _page.DoubleClick(ToPage(viewPoint)))
        {
            return;
        }

        if (_space || (_hand && !_textSelect && !_zoomTool))
        {
            BeginPan(viewPoint, MouseButton.Left);
        }
        else if (_textSelect)
        {
            BeginText(viewPoint);
        }
        else if (_zoomTool)
        {
            BeginZoom(viewPoint);
        }
        else
        {
            BeginDraw(viewPoint);
        }
    }

    internal void Move(Point viewPoint)
    {
        if (_page is null)
        {
            return;
        }

        if (_panning)
        {
            ContinuePan(viewPoint);
            return;
        }

        if (_draggingText)
        {
            ContinueText(viewPoint);
            return;
        }

        if (_zoomDragging)
        {
            ContinueZoom(viewPoint);
            return;
        }

        _page.PointerMove(ToPage(viewPoint));
    }

    internal void Release(Point viewPoint)
    {
        if (_panning && _panButton == MouseButton.Left)
        {
            EndPan();
            return;
        }

        if (_draggingText)
        {
            EndText(viewPoint);
            return;
        }

        if (_zoomDragging)
        {
            EndZoom(viewPoint);
            return;
        }

        if (!_drawing)
        {
            return;
        }

        EndDraw(viewPoint);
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Unloaded -= OnUnloaded;
        Unloaded += OnUnloaded;
        AttachZoomKeys();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Unloaded -= OnUnloaded;
        DetachZoomKeys();
        ClearZoomModifiers();
        DetachPage();
    }

    private void AttachZoomKeys()
    {
        DetachZoomKeys();
        _zoomKeys = Window.GetWindow(this);
        if (_zoomKeys is null)
        {
            return;
        }

        _zoomKeys.PreviewKeyDown += OnZoomModifierKey;
        _zoomKeys.PreviewKeyUp += OnZoomModifierKey;
        _zoomKeys.Deactivated += OnZoomWindowDeactivated;
    }

    private void DetachZoomKeys()
    {
        if (_zoomKeys is null)
        {
            return;
        }

        _zoomKeys.PreviewKeyDown -= OnZoomModifierKey;
        _zoomKeys.PreviewKeyUp -= OnZoomModifierKey;
        _zoomKeys.Deactivated -= OnZoomWindowDeactivated;
        _zoomKeys = null;
    }

    private void OnZoomModifierKey(object sender, KeyEventArgs e)
    {
        if (!_zoomTool)
        {
            return;
        }

        ModifierKeys flag;
        if (e.Key is Key.LeftShift or Key.RightShift)
        {
            flag = ModifierKeys.Shift;
        }
        else if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            flag = ModifierKeys.Control;
        }
        else
        {
            return;
        }

        if (e.RoutedEvent == Keyboard.PreviewKeyDownEvent)
        {
            _zoomModifiers |= flag;
        }
        else
        {
            _zoomModifiers &= ~flag;
        }

        UpdateCursor();
    }

    private void OnZoomFocusLost(object sender, KeyboardFocusChangedEventArgs e)
    {
        DropZoomModifiers();
    }

    private void OnZoomWindowDeactivated(object? sender, EventArgs e)
    {
        DropZoomModifiers();
    }

    private void DropZoomModifiers()
    {
        ClearZoomModifiers();
        if (_zoomTool)
        {
            UpdateCursor();
        }
    }

    private void ClearZoomModifiers()
    {
        _zoomModifiers = ModifierKeys.None;
    }

    private void DetachPage()
    {
        if (_page is null)
        {
            return;
        }

        _page.SelectionChanged -= OnPageSelectionChanged;
        _page.EditChanged -= OnEditChanged;
        _page.Rendered -= OnPageRendered;
        _page.ToolChanged -= OnToolChanged;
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

    private void OnPageRendered(object? sender, EventArgs e)
    {
        DrawPage();
    }

    private void OnToolChanged(object? sender, EventArgs e)
    {
        UpdateCursor();
    }

    private void DrawPage()
    {
        if (_page is null)
        {
            return;
        }

        DrawPageContent();
        Draw(_highlight, _page.Highlights);
        Draw(_bandPreview, _page.BandPreview);
        DrawText();
        Draw(_markup, _page.Marks);
        Draw(_overlay, _page.Overlay);
        Draw(_adorners, _page.Adorners);
    }

    private void DrawText()
    {
        using var context = _text.RenderOpen();
        if (_page is null || _page.IsBitmap)
        {
            return;
        }

        PageText.Draw(context, _page.Content, _fragments);
    }

    private void OnLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is null)
        {
            return;
        }

        Press(e.GetPosition(this), e.ClickCount);
        e.Handled = true;
    }

    private void OnLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_draggingText || _zoomDragging || _drawing || (_panning && _panButton == MouseButton.Left))
        {
            Release(e.GetPosition(this));
            e.Handled = true;
        }
    }

    internal bool RightDown(Point viewPoint)
    {
        if (_page is null || _panning || _draggingText || _zoomDragging)
        {
            return false;
        }

        if (_adorner is not null)
        {
            _adorner.Commit();
        }

        Focus();
        if (_drawing || _page.Pending)
        {
            var gesture = GestureContextMenu.Create(_page, EndInput);
            gesture.PlacementTarget = this;
            gesture.Placement = PlacementMode.MousePoint;
            OpenMenu(gesture);
            return true;
        }

        var point = ToPage(viewPoint);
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
            return true;
        }

        if (_page.TryPrepareTextBoxMenu(point))
        {
            var textMenu = new ContextMenu
            {
                PlacementTarget = this,
                Placement = PlacementMode.MousePoint
            };
            textMenu.Items.Add(FitItem());
            OpenMenu(textMenu);
            return true;
        }

        var idle = GestureContextMenu.Create(_page, EndInput);
        idle.PlacementTarget = this;
        idle.Placement = PlacementMode.MousePoint;
        OpenMenu(idle);
        return true;
    }

    private void OnRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (RightDown(e.GetPosition(this)))
        {
            e.Handled = true;
        }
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
        Move(e.GetPosition(this));
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_page is null || e.Delta == 0)
        {
            return;
        }

        e.Handled = true;
        ZoomAt(e.GetPosition(this), WheelZoom(e.Delta));
    }

    private void ZoomAt(Point cursor, double factor)
    {
        if (_page is null || factor <= 0 || !double.IsFinite(factor) || _zoom <= 0 || !double.IsFinite(_zoom))
        {
            return;
        }

        var next = ClampZoom(_zoom * factor);
        if (next == _zoom)
        {
            return;
        }

        var pageX = (cursor.X - _panX) / _zoom;
        var pageY = (cursor.Y - _panY) / _zoom;
        Place(next, cursor.X - (pageX * next), cursor.Y - (pageY * next));
    }

    private Point ViewCenter()
    {
        return new Point(RenderSize.Width / 2, RenderSize.Height / 2);
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        var drawing = _drawing;
        var moved = _panMoved;
        _panning = false;
        _panMoved = false;
        _draggingText = false;
        _zoomDragging = false;
        _drawing = false;
        ClearBand();
        if (drawing && _page is not null)
        {
            DrawCaptureLost?.Invoke(this, EventArgs.Empty);
        }

        UpdateCursor();
        if (moved)
        {
            Notify();
        }
    }

    private void BeginPan(Point viewPoint, MouseButton button)
    {
        if (_page is null)
        {
            return;
        }

        _panning = true;
        _panMoved = false;
        _panButton = button;
        _panStart = viewPoint;
        _originX = _panX;
        _originY = _panY;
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
        _panX = _originX + delta.X;
        _panY = _originY + delta.Y;
        _panMoved = delta.X != 0 || delta.Y != 0;
        ApplyTransform();
    }

    private void EndPan()
    {
        var moved = _panMoved;
        _panning = false;
        _panMoved = false;
        UpdateCursor();
        ReleaseCapture();
        if (moved)
        {
            Notify();
        }
    }

    private void BeginText(Point viewPoint)
    {
        _draggingText = true;
        _textOrigin = viewPoint;
        CaptureMouse();
        ContinueText(viewPoint);
    }

    private void ContinueText(Point viewPoint)
    {
        var hit = TextSelection.Hit(_fragments, ToPage(_textOrigin), ToPage(viewPoint));
        _selectedText = hit.Text;
        DrawBands(hit.Bands);
    }

    private void EndText(Point viewPoint)
    {
        ContinueText(viewPoint);
        _draggingText = false;
        ReleaseCapture();
    }

    private void BeginZoom(Point viewPoint)
    {
        _zoomDragging = true;
        _zoomOrigin = viewPoint;
        CaptureMouse();
        ContinueZoom(viewPoint);
    }

    private void ContinueZoom(Point viewPoint)
    {
        DrawBand(new Rect(_zoomOrigin, viewPoint));
    }

    private void EndZoom(Point viewPoint)
    {
        var band = new Rect(_zoomOrigin, viewPoint);
        _zoomDragging = false;
        ClearBand();
        ReleaseCapture();
        if (band.Width <= 0 || band.Height <= 0)
        {
            ZoomAt(_zoomOrigin, ZoomTool.ZoomOut(_zoomModifiers) ? 1d / WheelFactor : WheelFactor);
            return;
        }

        ZoomTo(band);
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
        _panMoved = false;
        _draggingText = false;
        _zoomDragging = false;
        _drawing = false;
        ClearBand();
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
        if (_zoom <= 0 || !double.IsFinite(_zoom))
        {
            return viewPoint;
        }

        return new Point((viewPoint.X - _panX) / _zoom, (viewPoint.Y - _panY) / _zoom);
    }

    private Rect PageRect(Point start, Point end)
    {
        return new Rect(ToPage(start), ToPage(end));
    }

    private void Capture()
    {
        var matrix = _page?.Transform.Value ?? Matrix.Identity;
        _zoom = matrix.M11 > 0 && double.IsFinite(matrix.M11) ? matrix.M11 : 1;
        _panX = double.IsFinite(matrix.OffsetX) ? matrix.OffsetX : 0;
        _panY = double.IsFinite(matrix.OffsetY) ? matrix.OffsetY : 0;
    }

    private void Place(double zoom, double panX, double panY)
    {
        _zoom = zoom;
        _panX = panX;
        _panY = panY;
        ApplyTransform();
        Notify();
    }

    private void ApplyTransform()
    {
        if (_page is null)
        {
            return;
        }

        _page.SetZoom(_zoom);
        _page.Pan(_panX, _panY);
        _root.Transform = (Transform)_page.Transform.Clone();
        if (_adorner is not null && _page.TryEditPlacement(out var placement))
        {
            _adorner.Move(ViewBounds(placement.Bounds), Zoom());
        }
    }

    private void ZoomTo(Rect band)
    {
        if (_page is null || band.Width <= 0 || band.Height <= 0)
        {
            return;
        }

        var view = RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            return;
        }

        var page = PageRect(band.TopLeft, band.BottomRight);
        if (page.Width <= 0 || page.Height <= 0 || !double.IsFinite(page.Width) || !double.IsFinite(page.Height))
        {
            return;
        }

        var zoom = ClampZoom(Math.Min(view.Width / page.Width, view.Height / page.Height));
        Place(zoom, ((view.Width - (page.Width * zoom)) / 2) - (page.X * zoom), ((view.Height - (page.Height * zoom)) / 2) - (page.Y * zoom));
    }

    private void DrawBands(IReadOnlyList<Rect> bands)
    {
        using var context = _selection.RenderOpen();
        if (bands.Count == 0)
        {
            return;
        }

        var brush = OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey).Clone();
        brush.Opacity = OverlayResources.Get<double>(OverlayResources.HighlightOpacityKey);
        brush.Freeze();
        foreach (var band in bands)
        {
            context.DrawRectangle(brush, null, band);
        }
    }

    private void DrawBand(Rect band)
    {
        using var context = _chrome.RenderOpen();
        if (band.Width <= 0 || band.Height <= 0)
        {
            return;
        }

        var ink = OverlayResources.Get<SolidColorBrush>(OverlayResources.CropBrushKey);
        var fill = ink.Clone();
        fill.Opacity = OverlayResources.Get<double>(OverlayResources.HighlightOpacityKey);
        fill.Freeze();
        var pen = new Pen(ink, OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        context.DrawRectangle(fill, pen, band);
    }

    private void ClearSelection()
    {
        _selectedText = string.Empty;
        using (_selection.RenderOpen())
        {
        }
    }

    private void ClearBand()
    {
        using (_chrome.RenderOpen())
        {
        }
    }

    private void Notify()
    {
        ViewChanged?.Invoke(this, EventArgs.Empty);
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
            _adorner = new TextEditAdorner(
                this,
                placement,
                CommitEditor,
                CancelEditor,
                _page.IsTypewriterEdit,
                OnEditorEscape,
                _page.IsBoxedEdit);
            layer.Add(_adorner);
            _adorner.Move(ViewBounds(placement.Bounds), Zoom());
            _adorner.FocusEditor();
            return;
        }

        _adorner.Apply(placement);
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
        var boxed = _page?.IsBoxedEdit == true;
        if (Mouse.LeftButton == MouseButtonState.Pressed && _page?.IsTypewriterEdit != true)
        {
            _suppressDraw = true;
            Dispatcher.BeginInvoke(() => _suppressDraw = false, DispatcherPriority.Input);
        }

        _page?.CommitEdit(text);
        if (boxed)
        {
            EditorEscape?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnEditorEscape()
    {
        EditorEscape?.Invoke(this, EventArgs.Empty);
    }

    private void CancelEditor()
    {
        _page?.CancelEdit();
    }

    private Rect ViewBounds(Rect pageBounds)
    {
        return new Rect(
            new Point((pageBounds.Left * _zoom) + _panX, (pageBounds.Top * _zoom) + _panY),
            new Point((pageBounds.Right * _zoom) + _panX, (pageBounds.Bottom * _zoom) + _panY));
    }

    internal double Zoom()
    {
        return _zoom > 0 && double.IsFinite(_zoom) ? _zoom : 1;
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
            Cursor = HandTool.Cursor;
            return;
        }

        if (_textSelect)
        {
            Cursor = TextSelectTool.Cursor;
            return;
        }

        if (_zoomTool)
        {
            Cursor = ZoomTool.Matching(_zoomModifiers);
            return;
        }

        if (_page.Tool is ISurfaceTool tool)
        {
            Cursor = tool.Cursor;
            return;
        }

        Cursor = _select ? SurfacePointerTool.Declared : Cursors.Cross;
    }

    private void DrawPageContent()
    {
        using var context = _content.RenderOpen();
        if (_page is null)
        {
            return;
        }

        var size = _page.Size;
        if (size.Width > 0 && size.Height > 0 && double.IsFinite(size.Width) && double.IsFinite(size.Height))
        {
            context.DrawRectangle(
                OverlayResources.Get<SolidColorBrush>(OverlayResources.PageFillKey),
                null,
                new Rect(size));
        }

        context.DrawDrawing(_page.Content);
    }

    private static void Draw(DrawingVisual visual, DrawingGroup group)
    {
        using var context = visual.RenderOpen();
        context.DrawDrawing(group);
    }

    private void ClearDrawings()
    {
        ClearDrawing(_content);
        ClearDrawing(_highlight);
        ClearDrawing(_bandPreview);
        ClearDrawing(_text);
        ClearDrawing(_markup);
        ClearDrawing(_overlay);
        ClearDrawing(_adorners);
        ClearDrawing(_selection);
        ClearDrawing(_chrome);
    }

    private static void ClearDrawing(DrawingVisual visual)
    {
        using var context = visual.RenderOpen();
    }
}
