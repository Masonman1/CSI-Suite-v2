using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<int, PageViewState> _memory = [];
    private readonly List<Border> _slots = [];
    private readonly List<Size> _sizes = [];
    private readonly Thickness _gap;
    private DocumentSession? _session;
    private Action<double, double>? _scrollBy;
    private bool _quiet;
    private bool _suppressScroll;
    private bool _hand;
    private bool _select;
    private bool _text;
    private bool _zoomTool;
    private bool _space;
    private double _scrollZoom = 1;
    private int _page;

    public DocumentPane(Grid root, SurfacePageView page, ScrollViewer scroll, Panel column, Thickness gap)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(column);
        Root = root;
        Page = page;
        Scroll = scroll;
        Column = column;
        _gap = gap;
        _scrollBy = ScrollBy;
        Page.ViewChanged += OnViewChanged;
        Page.SelectionChanged += OnSelectionChanged;
        Page.PreviewMouseDown += OnPreviewMouseDown;
        Scroll.ScrollChanged += OnScrollChanged;
        Scroll.PreviewMouseWheel += OnWheel;
        Scroll.PreviewMouseDown += OnPreviewMouseDown;
    }

    public Grid Root { get; }

    public SurfacePageView Page { get; }

    public ScrollViewer Scroll { get; }

    public Panel Column { get; }

    public ViewHistory History { get; } = new();

    public int Number => _page;

    public bool Scrolling { get; private set; }

    public bool IsEditing => Page.IsEditing || ColumnEditing();

    public Action<int, PageSurface>? Attach { get; set; }

    public event EventHandler? Activated;

    public event EventHandler? PageChanged;

    public event EventHandler? SelectionChanged;

    public void Reset()
    {
        _quiet = true;
        _session = null;
        _page = 0;
        CollapseScroll();
        _memory.Clear();
        History.Clear();
        _quiet = false;
    }

    public void Seed(PageViewState state)
    {
        _memory[state.Page] = state;
    }

    public PageViewState Read()
    {
        if (Scrolling)
        {
            return new PageViewState(_page, _scrollZoom, 0, 0);
        }

        var camera = Page.Camera();
        return new PageViewState(_page, camera.Zoom, camera.PanX, camera.PanY);
    }

    public void Show(DocumentSession session, int page, bool record)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (page < 1 || page > session.PageCount)
        {
            return;
        }

        _session = session;
        if (Scrolling)
        {
            ScrollToPage(page, record);
            return;
        }

        PresentSingle(session, page, record);
    }

    public void Restore(DocumentSession session, PageViewState state)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        _quiet = true;
        if (Scrolling)
        {
            CollapseScroll();
        }

        _memory[state.Page] = state;
        PresentSingle(session, state.Page, record: false);
        _quiet = false;
    }

    public void EnterScroll(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_page < 1 || Scrolling)
        {
            return;
        }

        _session = session;
        var camera = Page.Camera();
        _scrollZoom = camera.Zoom > 0 ? camera.Zoom : 1;
        _quiet = true;
        Scrolling = true;
        Page.Visibility = Visibility.Collapsed;
        Scroll.Visibility = Visibility.Visible;
        Build(session);
        ScrollToPage(_page, record: false);
        _quiet = false;
        ApplyPanTarget();
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_page < 1)
        {
            return;
        }

        _session = session;
        if (Scrolling)
        {
            var page = _page;
            _quiet = true;
            CollapseScroll();
            PresentSingle(session, page, record: false);
            _quiet = false;
        }

        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = Root.RenderSize;
        }

        Page.Fit(session.PageSize(_page), view);
    }

    public void ZoomIn()
    {
        if (Scrolling)
        {
            ZoomColumn(SurfacePageView.WheelZoom(1));
            return;
        }

        Page.ZoomIn();
    }

    public void ZoomOut()
    {
        if (Scrolling)
        {
            ZoomColumn(SurfacePageView.WheelZoom(-1));
            return;
        }

        Page.ZoomOut();
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Scrolling)
        {
            var size = session.PageSize(_page);
            if (size.Width <= 0 || Scroll.ViewportWidth <= 0)
            {
                return;
            }

            _scrollZoom = SurfacePageView.ClampZoom(Scroll.ViewportWidth / size.Width);
            LayoutSlots();
            ScrollToPage(_page, record: true);
            return;
        }

        Page.FitWidth();
    }

    public void ApplyTools(bool hand, bool select, bool text, bool zoom)
    {
        _hand = hand;
        _select = select;
        _text = text;
        _zoomTool = zoom;
        ApplyTools(Page);
        EachColumn(ApplyTools);
        ApplyPanTarget();
    }

    public void SetSpace(bool down)
    {
        _space = down;
        Page.SetSpace(down);
        EachColumn(view => view.SetSpace(down));
        ApplyPanTarget();
    }

    public void AttachShown()
    {
        if (_session is null || _page < 1)
        {
            return;
        }

        Attach?.Invoke(_page, _session.Page(_page));
        if (!Scrolling)
        {
            return;
        }

        for (var index = 0; index < _slots.Count; index++)
        {
            if (_slots[index].Child is not SurfacePageView)
            {
                continue;
            }

            var page = index + 1;
            Attach?.Invoke(page, _session.Page(page));
        }
    }

    public string SelectedText()
    {
        if (Page.SelectedText.Length > 0)
        {
            return Page.SelectedText;
        }

        foreach (var slot in _slots)
        {
            if (slot.Child is SurfacePageView view && view.SelectedText.Length > 0)
            {
                return view.SelectedText;
            }
        }

        return string.Empty;
    }

    public void FocusPage()
    {
        if (!Scrolling)
        {
            Page.Focus();
            return;
        }

        var index = _page - 1;
        if (index >= 0 && index < _slots.Count && _slots[index].Child is SurfacePageView view)
        {
            view.Focus();
            return;
        }

        Scroll.Focus();
    }

    private void PresentSingle(DocumentSession session, int page, bool record)
    {
        session.EnsureRendered(page);
        var surface = session.Page(page);
        if (_memory.TryGetValue(page, out var state))
        {
            surface.SetZoom(state.Zoom);
            surface.Pan(state.PanX, state.PanY);
        }

        Page.SetFragments(session.Fragments(page));
        Page.Show(surface);
        _page = page;
        Attach?.Invoke(page, surface);
        Remember();
        if (record)
        {
            History.Push(Read());
        }

        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Remember()
    {
        if (Scrolling || _page < 1)
        {
            return;
        }

        var camera = Page.Camera();
        _memory[_page] = new PageViewState(_page, camera.Zoom, camera.PanX, camera.PanY);
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (_quiet || Scrolling)
        {
            return;
        }

        Remember();
        History.Push(Read());
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        SelectionChanged?.Invoke(sender, e);
    }

    private void OnPreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void OnWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (!Scrolling || e.Delta == 0)
        {
            return;
        }

        e.Handled = true;
        ZoomColumn(SurfacePageView.WheelZoom(e.Delta));
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (!Scrolling || _suppressScroll || _session is null)
        {
            return;
        }

        LayoutSlots();
        Realize(_session);
        var page = PageAt(Scroll.VerticalOffset);
        if (page == _page)
        {
            return;
        }

        _page = page;
        if (_quiet)
        {
            return;
        }

        History.Push(Read());
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnColumnViewChanged(object? sender, EventArgs e)
    {
        if (!Scrolling || _quiet || sender is not SurfacePageView view)
        {
            return;
        }

        var camera = view.Camera();
        var page = PageOf(view);
        _quiet = true;
        CollapseScroll();
        if (page > 0)
        {
            _page = page;
        }

        Page.ApplyCamera(camera.Zoom, camera.PanX, camera.PanY, notify: false);
        _quiet = false;
        Remember();
        History.Push(Read());
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Build(DocumentSession session)
    {
        ClearColumn();
        for (var page = 1; page <= session.PageCount; page++)
        {
            var size = session.PageSize(page);
            _sizes.Add(size);
            var slot = new Border
            {
                Background = Scroll.Background,
                Margin = _gap,
                Tag = page
            };
            _slots.Add(slot);
            Column.Children.Add(slot);
        }

        LayoutSlots();
    }

    private void LayoutSlots()
    {
        var viewWidth = Scroll.ViewportWidth;
        for (var index = 0; index < _slots.Count; index++)
        {
            var size = _sizes[index];
            var scaledWidth = size.Width * _scrollZoom;
            var scaledHeight = size.Height * _scrollZoom;
            var width = viewWidth > scaledWidth ? viewWidth : scaledWidth;
            var slot = _slots[index];
            slot.Width = width;
            slot.Height = scaledHeight;
            if (slot.Child is not SurfacePageView view)
            {
                continue;
            }

            var panX = width > scaledWidth ? (width - scaledWidth) / 2 : 0;
            view.ApplyCamera(_scrollZoom, panX, 0, notify: false);
        }
    }

    private void Realize(DocumentSession session)
    {
        if (_slots.Count == 0)
        {
            return;
        }

        var top = Scroll.VerticalOffset;
        var viewport = Scroll.ViewportHeight;
        var bottom = viewport > 0 ? top + viewport : top + _slots[0].Height + _slots[0].Margin.Top + _slots[0].Margin.Bottom;
        var y = 0d;
        for (var index = 0; index < _slots.Count; index++)
        {
            var slot = _slots[index];
            var slotHeight = SlotHeight(slot);
            var visible = slotHeight > 0 && y < bottom && y + slotHeight > top;
            if (visible)
            {
                Ensure(session, index);
            }

            y += slotHeight;
        }
    }

    private void Ensure(DocumentSession session, int index)
    {
        var slot = _slots[index];
        if (slot.Child is SurfacePageView)
        {
            return;
        }

        var page = index + 1;
        session.EnsureRendered(page);
        var view = new SurfacePageView();
        view.SetWheelEnabled(false);
        view.ViewChanged += OnColumnViewChanged;
        view.SelectionChanged += OnSelectionChanged;
        view.PreviewMouseDown += OnPreviewMouseDown;
        view.SetFragments(session.Fragments(page));
        view.Show(session.Page(page));
        ApplyTools(view);
        var scaled = _sizes[index].Width * _scrollZoom;
        var panX = slot.Width > scaled ? (slot.Width - scaled) / 2 : 0;
        view.ApplyCamera(_scrollZoom, panX, 0, notify: false);
        slot.Child = view;
        Attach?.Invoke(page, session.Page(page));
    }

    private void ScrollToPage(int page, bool record)
    {
        _page = page;
        _suppressScroll = true;
        Scroll.ScrollToVerticalOffset(OffsetOf(page));
        _suppressScroll = false;
        if (_session is not null)
        {
            LayoutSlots();
            Realize(_session);
        }
        if (!record)
        {
            return;
        }

        History.Push(Read());
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ZoomColumn(double factor)
    {
        if (_session is null || factor <= 0)
        {
            return;
        }

        var next = SurfacePageView.ClampZoom(_scrollZoom * factor);
        if (next == _scrollZoom)
        {
            return;
        }

        var page = _page;
        _scrollZoom = next;
        LayoutSlots();
        ScrollToPage(page, record: true);
    }

    private void CollapseScroll()
    {
        Scrolling = false;
        Scroll.Visibility = Visibility.Collapsed;
        Page.Visibility = Visibility.Visible;
        ClearColumn();
        ApplyPanTarget();
    }

    private void ClearColumn()
    {
        Column.Children.Clear();
        _slots.Clear();
        _sizes.Clear();
    }

    private void ApplyTools(SurfacePageView view)
    {
        view.SetHand(_hand);
        view.SetSelect(_select);
        view.SetTextSelect(_text);
        view.SetZoomTool(_zoomTool);
        view.SetSpace(_space);
        view.SetPanTarget(Scrolling && (_hand || _space) ? _scrollBy : null);
    }

    private void ApplyPanTarget()
    {
        Page.SetPanTarget(Scrolling && (_hand || _space) ? _scrollBy : null);
        EachColumn(view => view.SetPanTarget(Scrolling && (_hand || _space) ? _scrollBy : null));
    }

    private void ScrollBy(double dx, double dy)
    {
        Scroll.ScrollToHorizontalOffset(Scroll.HorizontalOffset - dx);
        Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset - dy);
    }

    private void EachColumn(Action<SurfacePageView> apply)
    {
        foreach (var slot in _slots)
        {
            if (slot.Child is SurfacePageView view)
            {
                apply(view);
            }
        }
    }

    private bool ColumnEditing()
    {
        foreach (var slot in _slots)
        {
            if (slot.Child is SurfacePageView view && view.IsEditing)
            {
                return true;
            }
        }

        return false;
    }

    private int PageOf(SurfacePageView view)
    {
        for (var index = 0; index < _slots.Count; index++)
        {
            if (ReferenceEquals(_slots[index].Child, view))
            {
                return index + 1;
            }
        }

        return _page;
    }

    private int PageAt(double offset)
    {
        var y = 0d;
        for (var index = 0; index < _slots.Count; index++)
        {
            var height = SlotHeight(_slots[index]);
            if (offset < y + height)
            {
                return index + 1;
            }

            y += height;
        }

        return _slots.Count > 0 ? _slots.Count : _page;
    }

    private double OffsetOf(int page)
    {
        var y = 0d;
        var last = page - 1;
        if (last > _slots.Count)
        {
            last = _slots.Count;
        }

        for (var index = 0; index < last; index++)
        {
            y += SlotHeight(_slots[index]);
        }

        return y;
    }

    private static double SlotHeight(Border slot)
    {
        return slot.Height + slot.Margin.Top + slot.Margin.Bottom;
    }
}
