using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<int, PageViewState> _memory = [];
    private readonly Dictionary<int, Border> _shown = [];
    private readonly Dictionary<int, Size> _known = [];
    private readonly Thickness _gap;
    private DocumentSession? _session;
    private CancellationTokenSource? _render;
    private Action<double, double>? _scrollBy;
    private Border? _lead;
    private Border? _tail;
    private Size _estimate;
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

    public Task Ready { get; private set; } = Task.CompletedTask;

    public bool Scrolling { get; private set; }

    public bool IsEditing => Page.IsEditing || ColumnEditing();

    public Action<int, PageSurface>? Attach { get; set; }

    public event EventHandler? Activated;

    public event EventHandler? PageChanged;

    public event EventHandler? SelectionChanged;

    public void Reset()
    {
        _quiet = true;
        CancelRender();
        DropHeld();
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
        OpenColumn(session);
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
            var size = Known(session, _page);
            if (size.Width <= 0 || Scroll.ViewportWidth <= 0)
            {
                return;
            }

            _scrollZoom = SurfacePageView.ClampZoom(Scroll.ViewportWidth / size.Width);
            LayoutShown();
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
        if (text)
        {
            SupplyText();
        }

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

        AttachPage(_page);
        if (!Scrolling)
        {
            return;
        }

        foreach (var pair in _shown)
        {
            if (pair.Key == _page)
            {
                continue;
            }

            AttachPage(pair.Key);
        }
    }

    public string SelectedText()
    {
        if (Page.SelectedText.Length > 0)
        {
            return Page.SelectedText;
        }

        foreach (var slot in _shown.Values)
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

        if (_shown.TryGetValue(_page, out var slot) && slot.Child is SurfacePageView view)
        {
            view.Focus();
            return;
        }

        Scroll.Focus();
    }

    private void AttachPage(int page)
    {
        if (_session is null)
        {
            return;
        }

        Attach?.Invoke(page, _session.Page(page));
    }

    private void PresentSingle(DocumentSession session, int page, bool record)
    {
        if (_page != page)
        {
            if (_page > 0)
            {
                session.Drop(_page);
                session.Abandon(_page);
            }

            session.Hold(page);
        }
        var surface = session.Page(page);
        if (_memory.TryGetValue(page, out var state))
        {
            surface.SetZoom(state.Zoom);
            surface.Pan(state.PanX, state.PanY);
        }

        Page.Show(surface);
        _page = page;
        Remember();
        if (record)
        {
            History.Push(Read());
        }

        PageChanged?.Invoke(this, EventArgs.Empty);
        CancelRender();
        _render = new CancellationTokenSource();
        Ready = FinishShowAsync(session, page, surface, _render.Token);
    }

    private async Task FinishShowAsync(DocumentSession session, int page, PageSurface surface, CancellationToken cancellationToken)
    {
        await session.EnsureRenderedAsync(page, cancellationToken);
        if (cancellationToken.IsCancellationRequested || _page != page)
        {
            return;
        }

        IReadOnlyList<PageFragment>? fragments = null;
        if (_text)
        {
            fragments = await session.FragmentsAsync(page);
        }

        await Page.Dispatcher.InvokeAsync(() =>
        {
            if (cancellationToken.IsCancellationRequested || _page != page)
            {
                return;
            }

            if (fragments is not null)
            {
                Page.SetFragments(fragments);
            }

            Attach?.Invoke(page, surface);
            Ready = Task.CompletedTask;
        }).Task.ConfigureAwait(true);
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

    private void OpenColumn(DocumentSession session)
    {
        ClearColumn();
        _estimate = session.PageSize(_page);
        _known[_page] = _estimate;
        _lead = new Border();
        _tail = new Border();
        Column.Children.Add(_lead);
        Column.Children.Add(_tail);
        PlaceSpacers();
    }

    private void Realize(DocumentSession session)
    {
        if (_lead is null || _tail is null || session.PageCount < 1)
        {
            return;
        }

        var top = Scroll.VerticalOffset;
        var viewport = Scroll.ViewportHeight;
        if (viewport <= 0)
        {
            viewport = SlotHeight(_page > 0 ? _page : 1);
        }

        var current = PageAt(top);
        var first = Math.Max(1, current - 1);
        var last = Math.Min(session.PageCount, current + 1);
        var bottom = top + viewport;
        ReleaseOutside(first, last, top, bottom);
        for (var page = first; page <= last; page++)
        {
            if (Intersects(page, top, bottom))
            {
                Ensure(session, page);
            }
        }

        PlaceSpacers();
        LayoutShown();
    }

    private void ReleaseOutside(int first, int last, double top, double bottom)
    {
        var remove = new List<int>();
        foreach (var pair in _shown)
        {
            if (pair.Key < first || pair.Key > last || !Intersects(pair.Key, top, bottom))
            {
                remove.Add(pair.Key);
            }
        }

        foreach (var page in remove)
        {
            _session?.Drop(page);
            _session?.Abandon(page);
            var slot = _shown[page];
            if (slot.Child is SurfacePageView view)
            {
                view.ViewChanged -= OnColumnViewChanged;
                view.SelectionChanged -= OnSelectionChanged;
                view.PreviewMouseDown -= OnPreviewMouseDown;
            }

            Column.Children.Remove(slot);
            _shown.Remove(page);
        }
    }

    private void Ensure(DocumentSession session, int page)
    {
        if (_shown.ContainsKey(page))
        {
            return;
        }

        session.Hold(page);
        var surface = session.Page(page);
        var view = new SurfacePageView();
        view.SetWheelEnabled(false);
        view.ViewChanged += OnColumnViewChanged;
        view.SelectionChanged += OnSelectionChanged;
        view.PreviewMouseDown += OnPreviewMouseDown;
        view.Show(surface);
        ApplyTools(view);
        var slot = new Border
        {
            Background = Scroll.Background,
            Margin = _gap,
            Tag = page,
            Child = view
        };
        _shown.Add(page, slot);
        Insert(slot, page);
        _ = FinishEnsureAsync(session, page, surface, view);
    }

    private async Task FinishEnsureAsync(DocumentSession session, int page, PageSurface surface, SurfacePageView view)
    {
        await session.EnsureRenderedAsync(page);
        IReadOnlyList<PageFragment>? fragments = null;
        if (_text)
        {
            fragments = await session.FragmentsAsync(page);
        }

        await view.Dispatcher.InvokeAsync(() =>
        {
            if (!_shown.ContainsKey(page))
            {
                return;
            }

            if (fragments is not null)
            {
                view.SetFragments(fragments);
            }

            Attach?.Invoke(page, surface);
        }).Task.ConfigureAwait(true);
    }

    private void Insert(Border slot, int page)
    {
        var index = 1;
        for (var cursor = 1; cursor < Column.Children.Count - 1; cursor++)
        {
            if (Column.Children[cursor] is Border border && border.Tag is int other && other < page)
            {
                index = cursor + 1;
            }
        }

        Column.Children.Insert(index, slot);
    }

    private void LayoutShown()
    {
        if (_session is null)
        {
            return;
        }

        var viewWidth = Scroll.ViewportWidth;
        foreach (var pair in _shown)
        {
            var size = Known(_session, pair.Key);
            var scaledWidth = size.Width * _scrollZoom;
            var scaledHeight = size.Height * _scrollZoom;
            var width = viewWidth > scaledWidth ? viewWidth : scaledWidth;
            var slot = pair.Value;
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

    private void PlaceSpacers()
    {
        if (_lead is null || _tail is null || _session is null)
        {
            return;
        }

        var first = _session.PageCount + 1;
        var last = 0;
        foreach (var page in _shown.Keys)
        {
            if (page < first)
            {
                first = page;
            }

            if (page > last)
            {
                last = page;
            }
        }

        if (last < 1)
        {
            _lead.Height = 0;
            _tail.Height = Extent();
            return;
        }

        _lead.Height = OffsetOf(first);
        _tail.Height = Math.Max(0, Extent() - OffsetOf(last + 1));
    }

    private void ScrollToPage(int page, bool record)
    {
        _page = page;
        _suppressScroll = true;
        Scroll.ScrollToVerticalOffset(OffsetOf(page));
        _suppressScroll = false;
        if (_session is not null)
        {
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
        LayoutShown();
        PlaceSpacers();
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
        foreach (var slot in _shown.Values)
        {
            if (slot.Child is SurfacePageView view)
            {
                view.ViewChanged -= OnColumnViewChanged;
                view.SelectionChanged -= OnSelectionChanged;
                view.PreviewMouseDown -= OnPreviewMouseDown;
            }
        }

        DropHeld();
        Column.Children.Clear();
        _shown.Clear();
        _known.Clear();
        _lead = null;
        _tail = null;
        _estimate = default;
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

    private void SupplyText()
    {
        if (_session is null || _page < 1)
        {
            return;
        }

        _ = SupplyTextAsync();
    }

    private async Task SupplyTextAsync()
    {
        if (_session is null || _page < 1)
        {
            return;
        }

        if (!Scrolling)
        {
            var pageFragments = await _session.FragmentsAsync(_page);
            await Page.Dispatcher.InvokeAsync(() => Page.SetFragments(pageFragments)).Task.ConfigureAwait(true);
            return;
        }

        foreach (var pair in _shown)
        {
            if (pair.Value.Child is SurfacePageView view)
            {
                var fragments = await _session.FragmentsAsync(pair.Key);
                await view.Dispatcher.InvokeAsync(() => view.SetFragments(fragments)).Task.ConfigureAwait(true);
            }
        }
    }

    private void CancelRender()
    {
        if (_render is null)
        {
            return;
        }

        _render.Cancel();
        _render.Dispose();
        _render = null;
    }

    private void DropHeld()
    {
        if (_session is null)
        {
            return;
        }

        if (!Scrolling && _page > 0)
        {
            _session.Drop(_page);
        }

        foreach (var page in _shown.Keys)
        {
            _session.Drop(page);
        }
    }

    private void ScrollBy(double dx, double dy)
    {
        Scroll.ScrollToHorizontalOffset(Scroll.HorizontalOffset - dx);
        Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset - dy);
    }

    private void EachColumn(Action<SurfacePageView> apply)
    {
        foreach (var slot in _shown.Values)
        {
            if (slot.Child is SurfacePageView view)
            {
                apply(view);
            }
        }
    }

    private bool ColumnEditing()
    {
        foreach (var slot in _shown.Values)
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
        foreach (var pair in _shown)
        {
            if (ReferenceEquals(pair.Value.Child, view))
            {
                return pair.Key;
            }
        }

        return _page;
    }

    private int PageAt(double offset)
    {
        if (_session is null || _session.PageCount < 1)
        {
            return _page;
        }

        var y = 0d;
        for (var page = 1; page <= _session.PageCount; page++)
        {
            var height = SlotHeight(page);
            if (offset < y + height)
            {
                return page;
            }

            y += height;
        }

        return _session.PageCount;
    }

    private double OffsetOf(int page)
    {
        var y = 0d;
        var last = page - 1;
        if (_session is not null && last > _session.PageCount)
        {
            last = _session.PageCount;
        }

        for (var index = 1; index <= last; index++)
        {
            y += SlotHeight(index);
        }

        return y;
    }

    private double Extent()
    {
        if (_session is null)
        {
            return 0;
        }

        var total = 0d;
        for (var page = 1; page <= _session.PageCount; page++)
        {
            total += SlotHeight(page);
        }

        return total;
    }

    private bool Intersects(int page, double top, double bottom)
    {
        var start = OffsetOf(page);
        var height = SlotHeight(page);
        return height > 0 && start < bottom && start + height > top;
    }

    private double SlotHeight(int page)
    {
        var size = _known.TryGetValue(page, out var known) ? known : _estimate;
        return (size.Height * _scrollZoom) + _gap.Top + _gap.Bottom;
    }

    private Size Known(DocumentSession session, int page)
    {
        if (_known.TryGetValue(page, out var size))
        {
            return size;
        }

        size = session.PageSize(page);
        _known[page] = size;
        return size;
    }
}
