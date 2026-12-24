using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using Common.UI;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<DocumentSession, DocumentViewState> _views = [];
    private readonly HashSet<DocumentSession> _hydrated = [];
    private readonly UIPersistence _store;
    private readonly string _key;
    private DocumentViewState _view = new();
    private DocumentSession? _session;
    private CancellationTokenSource? _render;
    private Task _renderWork = Task.CompletedTask;
    private Task _persist = Task.CompletedTask;
    private readonly HashSet<int> _held = [];
    private bool _quiet;
    private bool _hand;
    private bool _select;
    private bool _text;
    private bool _zoomTool;
    private bool _space;
    private bool _record;
    private int _ready;

    public DocumentPane(Grid root, SurfacePageView page, UIPersistence store, string key)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrEmpty(key);
        Root = root;
        Page = page;
        Continuous = new ContinuousPages();
        _store = store;
        _key = key;
        Tabs = CreateTabs();
        Place(root, page, Tabs);
        Tabs.SelectionChanged += OnTabSelectionChanged;
        Tabs.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnTabPreviewMouseDown), true);
        Tabs.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnTabButtonClick));
        Tabs.Loaded += OnTabsLoaded;
        Page.ViewChanged += OnViewChanged;
        Page.SelectionChanged += OnSelectionChanged;
        Page.DrawCaptureLost += OnDrawCaptureLost;
        Page.EditorEscape += OnEditorEscape;
        Page.PreviewMouseDown += OnPreviewMouseDown;
        Continuous.Scroll.PreviewMouseDown += OnPreviewMouseDown;
        Continuous.ViewportChanged += OnContinuousViewport;
        Root.SizeChanged += OnRootSizeChanged;
        Page.SizeChanged += OnRootSizeChanged;
        Continuous.Scroll.SizeChanged += OnRootSizeChanged;
    }

    public Grid Root { get; }

    public SurfacePageView Page { get; }

    public ContinuousPages Continuous { get; }

    public TabControl Tabs { get; }

    public int TabCount => Tabs.Items.Count;

    public ViewHistory History { get; } = new();

    public DocumentSession? Session => _session;

    public DocumentViewState View => _view;

    public int Number => _view.Page;

    public Task Ready { get; private set; } = Task.CompletedTask;

    public bool IsEditing => Page.IsEditing;

    public void CommitOpenEditor()
    {
        Page.CommitOpenEditor();
    }

    public Action<int, PageSurface>? Attach { get; set; }

    public Action<string>? Report { get; set; }

    public event EventHandler? Activated;

    public event EventHandler? PageChanged;

    public event EventHandler? SelectionChanged;

    public event EventHandler? DrawCaptureLost;

    public event EventHandler? EditorEscape;

    public event EventHandler? SessionChanged;

    public event EventHandler<DocumentSession>? TabClosed;

    public void Reset()
    {
        _quiet = true;
        CancelRender();
        DropHeld();
        Remember();
        Bind(null);
        _record = false;
        History.Clear();
        _views.Clear();
        _hydrated.Clear();
        _view.Clear();
        ClearTabs();
        Page.Clear();
        Continuous.Hide();
        Root.Children.Remove(Continuous.Scroll);
        Page.Visibility = Visibility.Visible;
        ActivateTab(null);
        _ready++;
        Ready = Task.CompletedTask;
        _quiet = false;
    }

    public Task SaveAsync()
    {
        Remember();
        var pending = new List<(DocumentSession Session, DocumentViewState View)>();
        foreach (var pair in _views)
        {
            pending.Add((pair.Key, Copy(pair.Value)));
        }

        return SavePendingAsync(pending);
    }

    public Position Read()
    {
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            return _view.Position;
        }

        var zoom = Page.Zoom();
        var center = Page.Center();
        var horizontal = LocalHorizontal(center.X, _view.Page, zoom, SingleViewportWidth());
        return Position.SinglePage(
            _view.Page,
            zoom,
            new Point(horizontal, center.Y),
            horizontal);
    }

    public void SetPosition(Position position)
    {
        if (position.Mode == DocumentViewMode.Continuous)
        {
            var page = position.AnchorPage >= 1 ? position.AnchorPage : 1;
            var zoom = position.Zoom > 0 && double.IsFinite(position.Zoom)
                ? position.Zoom
                : Continuous.Zoom;
            position = Position.Continuous(
                position.AnchorPage,
                position.Zoom,
                WithinPageOffset.Clamp(position.OffsetWithinPage, PageHeight(page) * zoom),
                position.HorizontalOffset);
        }

        _view.SetPosition(position);
        ApplyPosition(position);
    }

    public void ToggleMode()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        SetMode(session, _view.Mode == DocumentViewMode.Continuous
            ? DocumentViewMode.SinglePage
            : DocumentViewMode.Continuous);
    }

    public void SetMode(DocumentSession session, DocumentViewMode mode)
    {
        ArgumentNullException.ThrowIfNull(session);
        Bind(session);
        _ready++;
        if (mode == DocumentViewMode.Continuous)
        {
            Ready = EnterContinuousAsync(session);
            return;
        }

        LeaveContinuous(session);
    }

    public void AddTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (HasTab(session))
        {
            return;
        }

        AddTabItem(session);
        ActivateTab(_session);
        RefreshTabs();
    }

    public bool HasTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return FindTab(session) is not null;
    }

    public DocumentSession? SessionAt(int index)
    {
        if (index < 0 || index >= Tabs.Items.Count)
        {
            return null;
        }

        return SessionOf(Tabs.Items[index]);
    }

    public void RefreshTabs()
    {
        foreach (var item in TabItems())
        {
            ApplyTabHeight(item);
        }
    }

    public void DropTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!HasTab(session))
        {
            return;
        }

        var showing = ReferenceEquals(_session, session);
        RemoveTabItem(session);
        if (showing)
        {
            Remember();
        }

        if (_views.TryGetValue(session, out var dropping))
        {
            QueuePersist(session, Copy(dropping));
        }

        _views.Remove(session);
        _hydrated.Remove(session);
        if (!showing)
        {
            return;
        }

        CancelRender();
        ShowSinglePageSurface();
        Bind(null);
        History.Clear();
        Page.Clear();
        if (SessionAt(0) is DocumentSession next)
        {
            Select(next);
            return;
        }

        ActivateTab(null);
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Select(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!HasTab(session))
        {
            AddTab(session);
        }

        if (ReferenceEquals(_session, session) && _view.Page > 0)
        {
            ActivateTab(session);
            return;
        }

        var outgoing = _session;
        Remember();
        if (outgoing is not null && !ReferenceEquals(outgoing, session))
        {
            ShowSinglePageSurface();
        }

        Bind(session);
        ActivateTab(session);
        SessionChanged?.Invoke(this, EventArgs.Empty);
        _ready++;
        Ready = SelectAsync(session, outgoing);
    }

    public void Show(DocumentSession session, int page, bool record)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (page < 1 || page > session.PageCount)
        {
            return;
        }

        if (_session is not null && !ReferenceEquals(_session, session))
        {
            ShowSinglePageSurface();
        }

        Bind(session);
        _ready++;
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            Ready = ShowContinuousAsync(session, page, record);
            ActivateTab(session);
            return;
        }

        if (_hydrated.Contains(session))
        {
            Ready = PresentSingle(session, page, record);
        }
        else
        {
            Ready = ShowAsync(session, page, record);
        }

        ActivateTab(session);
    }

    public void Restore(DocumentSession session, Position state)
    {
        ArgumentNullException.ThrowIfNull(session);
        Bind(session);
        _ready++;
        Ready = RestoreAsync(session, state);
        ActivateTab(session);
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Page < 1)
        {
            return;
        }

        Bind(session);
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = Root.RenderSize;
        }

        var size = session.PageSize(_view.Page);
        var zoom = FitZoom(view, size, FitStyle.Both);
        if (zoom <= 0)
        {
            return;
        }

        var position = SinglePageFromCenter(_view.Page, zoom, new Point(size.Width / 2, size.Height / 2));
        SetPosition(position);
        _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
        History.Push(Read());
    }

    public void ApplyView(DocumentSession session, Position? historical = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Page < 1)
        {
            return;
        }

        Bind(session);
        Root.UpdateLayout();
        Page.UpdateLayout();
        if (historical is { } state)
        {
            SetPosition(state);
            return;
        }

        if (_view.TryGet(_view.Page, out var saved))
        {
            SetPosition(SinglePageFromCenter(saved.Page, saved.Scale, saved.Center));
            return;
        }

        ShowFitted(session);
    }

    public void ZoomIn()
    {
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            ZoomContinuous(SurfacePageView.WheelZoom(1));
            return;
        }

        ZoomSingle(SurfacePageView.WheelZoom(1));
    }

    public void ZoomOut()
    {
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            ZoomContinuous(SurfacePageView.WheelZoom(-1));
            return;
        }

        ZoomSingle(SurfacePageView.WheelZoom(-1));
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            FitContinuousWidth(session);
            return;
        }

        var size = session.PageSize(_view.Page);
        var view = Page.RenderSize;
        var zoom = FitZoom(view, size, FitStyle.Width);
        if (zoom <= 0)
        {
            return;
        }

        SetPosition(SinglePageFromCenter(_view.Page, zoom, new Point(view.Width / (2 * zoom), view.Height / (2 * zoom))));
        _view.Write(new PageViewState(_view.Page, zoom, Page.Center()));
        History.Push(Read());
    }

    public void ApplyTools(bool hand, bool select, bool text, bool zoom)
    {
        _hand = hand;
        _select = select;
        _text = text;
        _zoomTool = zoom;
        Page.SetHand(_hand);
        Page.SetSelect(_select);
        Page.SetTextSelect(_text);
        Page.SetZoomTool(_zoomTool);
        Page.SetSpace(_space);
        if (text)
        {
            SupplyText();
        }
    }

    public void SetSpace(bool down)
    {
        _space = down;
        Page.SetSpace(down);
    }

    public void AttachShown()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        Attach?.Invoke(_view.Page, _session.Page(_view.Page));
    }

    public string SelectedText()
    {
        return Page.SelectedText;
    }

    public void FocusPage()
    {
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            Continuous.Scroll.Focus();
            return;
        }

        Page.Focus();
    }

    public void Remember()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        if (_view.Mode == DocumentViewMode.Continuous)
        {
            return;
        }

        var position = Read();
        SetPosition(position);
        _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
    }

    public void Forget(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (ReferenceEquals(_session, session))
        {
            Remember();
        }

        if (_views.TryGetValue(session, out var dropping))
        {
            QueuePersist(session, Copy(dropping));
        }

        _views.Remove(session);
        _hydrated.Remove(session);
        RemoveTabItem(session);
        if (ReferenceEquals(_session, session))
        {
            CancelRender();
            ShowSinglePageSurface();
            Bind(null);
            History.Clear();
            Page.Clear();
            ActivateTab(null);
        }
    }

    private async Task SelectAsync(DocumentSession session, DocumentSession? outgoing)
    {
        var ready = _ready;
        if (outgoing is not null && _views.TryGetValue(outgoing, out var previous))
        {
            await PersistAsync(outgoing, previous).ConfigureAwait(true);
        }

        await HydrateAsync(session).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        var saved = StateFor(session);
        if (saved.Mode == DocumentViewMode.Continuous && saved.Page >= 1 && saved.Page <= session.PageCount)
        {
            await EnterContinuousAsync(session).ConfigureAwait(true);
            await Root.Dispatcher.InvokeAsync(() =>
            {
                ActivateTab(session);
                SessionChanged?.Invoke(this, EventArgs.Empty);
            }).Task.ConfigureAwait(true);
            return;
        }

        if (saved.Page >= 1 && saved.Page <= session.PageCount && saved.TryGet(saved.Page, out var state))
        {
            await PresentSingle(
                session,
                state.Page,
                record: false,
                SinglePageFromCenter(state.Page, state.Scale, state.Center)).ConfigureAwait(true);
            await Root.Dispatcher.InvokeAsync(() =>
            {
                ActivateTab(session);
                SessionChanged?.Invoke(this, EventArgs.Empty);
            }).Task.ConfigureAwait(true);
            return;
        }

        await PresentSingle(session, 1, record: true).ConfigureAwait(true);
        await Root.Dispatcher.InvokeAsync(() =>
        {
            ActivateTab(session);
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }).Task.ConfigureAwait(true);
    }

    private async Task ShowAsync(DocumentSession session, int page, bool record)
    {
        var ready = _ready;
        await HydrateAsync(session).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        if (_view.Mode == DocumentViewMode.Continuous)
        {
            await ShowContinuousAsync(session, page, record).ConfigureAwait(true);
            return;
        }

        await PresentSingle(session, page, record).ConfigureAwait(true);
    }

    private async Task EnterContinuousAsync(DocumentSession session)
    {
        var ready = _ready;
        await HydrateAsync(session).ConfigureAwait(true);
        await session.EnsureSizesAsync().ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        await Root.Dispatcher.InvokeAsync(() =>
        {
            _quiet = true;
            DropHeld();
            if (!Root.Children.Contains(Continuous.Scroll))
            {
                Root.Children.Add(Continuous.Scroll);
                Grid.SetRow(Continuous.Scroll, 1);
            }

            Page.Visibility = Visibility.Collapsed;
            var items = ItemsOf(session);
            Continuous.Show(items, ContinuousZoom(), PageGap());
            Root.UpdateLayout();
            Continuous.Scroll.UpdateLayout();
            var position = ContinuousPosition();
            SetPosition(position);
            PageChanged?.Invoke(this, EventArgs.Empty);
            _quiet = false;
        }).Task.ConfigureAwait(true);
        await RenderVisibleClipsAsync(session).ConfigureAwait(true);
    }

    private async Task ShowContinuousAsync(DocumentSession session, int page, bool record)
    {
        var ready = _ready;
        await HydrateAsync(session).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        if (_view.Mode != DocumentViewMode.Continuous || Continuous.Scroll.Visibility != Visibility.Visible)
        {
            await EnterContinuousAsync(session).ConfigureAwait(true);
        }

        if (ready != _ready)
        {
            return;
        }

        await Root.Dispatcher.InvokeAsync(() =>
        {
            var zoom = _view.Zoom > 0 ? _view.Zoom : Continuous.Zoom;
            SetPosition(Position.Continuous(page, zoom, 0, 0));
            _record = record;
            PageChanged?.Invoke(this, EventArgs.Empty);
            if (_record)
            {
                History.Push(Read());
            }
        }).Task.ConfigureAwait(true);
        await RenderVisibleClipsAsync(session).ConfigureAwait(true);
    }

    private void LeaveContinuous(DocumentSession session)
    {
        Position? position = null;
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            position = SinglePagePosition();
        }

        _quiet = true;
        try
        {
            ShowSinglePageSurface();
            var page = position?.Page ?? (_view.Page >= 1 ? _view.Page : 1);
            Ready = PresentSingle(session, page, record: false, position);
            if (position is { } converted)
            {
                _view.Write(new PageViewState(converted.Page, converted.Zoom, converted.Center));
            }
        }
        finally
        {
            _quiet = false;
        }
    }

    private void ShowSinglePageSurface()
    {
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Continuous.Hide();
            DropHeld();
            Root.Children.Remove(Continuous.Scroll);
            Page.Visibility = Visibility.Visible;
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ZoomContinuous(double factor)
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        var previous = _view.Zoom > 0 ? _view.Zoom : Continuous.Zoom;
        var next = SurfacePageView.ClampZoom(previous * factor);
        if (next == previous)
        {
            return;
        }

        var anchorPage = _view.Position.AnchorPage >= 1 ? _view.Position.AnchorPage : Continuous.CurrentPage();
        var scale = next / previous;
        var within = _view.Position.OffsetWithinPage * scale;
        SetPosition(Position.Continuous(anchorPage, next, within, _view.Position.HorizontalOffset));
        History.Push(Read());
        DiscardedTaskFault.Observe(RenderVisibleClipsAsync(session), Root.Dispatcher, Report);
    }

    private void FitContinuousWidth(DocumentSession session)
    {
        if (_view.Page < 1)
        {
            return;
        }

        var zoom = FitZoom(Continuous.Viewport, session.PageSize(_view.Page), FitStyle.Width);
        if (zoom <= 0)
        {
            return;
        }

        var anchorPage = _view.Position.AnchorPage >= 1 ? _view.Position.AnchorPage : Continuous.CurrentPage();
        SetPosition(Position.Continuous(anchorPage, zoom, 0, 0));
        DiscardedTaskFault.Observe(RenderVisibleClipsAsync(session), Root.Dispatcher, Report);
    }

    private void OnContinuousViewport(object? sender, EventArgs e)
    {
        if (_quiet || _session is null || _view.Mode != DocumentViewMode.Continuous)
        {
            return;
        }

        var previous = _view.Page;
        var zoom = Continuous.Zoom;
        var anchor = ViewportPages.Anchor(Continuous.PageIds, Continuous.Sizes, Continuous.Offset, zoom, Continuous.Gap);
        SetPosition(Position.Continuous(
            anchor.Page,
            zoom,
            anchor.Offset,
            ViewportPages.LocalHorizontal(
                Continuous.Scroll.HorizontalOffset,
                PageWidth(anchor.Page),
                ContinuousViewportWidth(),
                zoom)));
        if (_view.Page > 0 && _view.Page != previous)
        {
            PageChanged?.Invoke(this, EventArgs.Empty);
        }

        DiscardedTaskFault.Observe(RenderVisibleClipsAsync(_session), Root.Dispatcher, Report);
    }

    private async Task RenderVisibleClipsAsync(DocumentSession session)
    {
        CancelRender();
        var cancel = new CancellationTokenSource();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _render = cancel;
        _renderWork = done.Task;
        var token = cancel.Token;
        try
        {
            IReadOnlyList<PageClip> clips = [];
            await Root.Dispatcher.InvokeAsync(() =>
            {
                clips = Continuous.VisibleClips();
                HoldVisible(session, clips);
            }).Task.ConfigureAwait(true);
            var dpi = ClipDpi(Continuous.Zoom);
            foreach (var clip in clips)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                var image = await session.EnsureClipAsync(clip.Page, clip.Bounds, dpi, token).ConfigureAwait(true);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                await Root.Dispatcher.InvokeAsync(() =>
                {
                    Continuous.ApplySurface(clip.Page, session.Page(clip.Page));
                    Continuous.ApplyClip(image);
                }).Task.ConfigureAwait(true);
            }
        }
        finally
        {
            done.TrySetResult();
        }
    }

    private void HoldVisible(DocumentSession session, IReadOnlyList<PageClip> clips)
    {
        var next = new HashSet<int>();
        foreach (var clip in clips)
        {
            next.Add(clip.Page);
        }

        foreach (var page in _held.ToArray())
        {
            if (!next.Contains(page))
            {
                DropHeld(page);
            }
        }

        foreach (var page in next)
        {
            if (_held.Add(page))
            {
                session.Hold(page);
            }
        }
    }

    private Position ContinuousPosition()
    {
        var current = _view.Position;
        if (current.Mode == DocumentViewMode.Continuous && current.AnchorPage >= 1)
        {
            var storedZoom = current.Zoom > 0 && double.IsFinite(current.Zoom)
                ? SurfacePageView.ClampZoom(current.Zoom)
                : ContinuousZoom();
            return Position.Continuous(
                current.AnchorPage,
                storedZoom,
                current.OffsetWithinPage,
                current.HorizontalOffset);
        }

        var page = current.Page >= 1 ? current.Page : 1;
        var zoom = ContinuousZoom();
        var viewport = Continuous.Viewport;
        var width = viewport.Width;
        var height = viewport.Height;
        if (width <= 0 || height <= 0)
        {
            width = Page.RenderSize.Width;
            height = Page.RenderSize.Height;
        }

        if (width <= 0 || height <= 0)
        {
            width = Root.RenderSize.Width;
            height = Root.RenderSize.Height;
        }

        var within = 0d;
        if (height > 0 && zoom > 0 && double.IsFinite(current.Center.Y) && double.IsFinite(zoom) && double.IsFinite(height))
        {
            within = (current.Center.Y * zoom) - (height / 2);
        }

        return Position.Continuous(page, zoom, within, current.HorizontalOffset);
    }

    private Position SinglePagePosition()
    {
        var current = _view.Position;
        var page = current.AnchorPage >= 1 ? current.AnchorPage : 1;
        var zoom = current.Zoom > 0 && double.IsFinite(current.Zoom)
            ? SurfacePageView.ClampZoom(current.Zoom)
            : 1;
        var viewport = Continuous.Viewport;
        var width = viewport.Width;
        var height = viewport.Height;
        if (width <= 0 || height <= 0)
        {
            width = Page.RenderSize.Width;
            height = Page.RenderSize.Height;
        }

        if (width <= 0 || height <= 0)
        {
            width = Root.RenderSize.Width;
            height = Root.RenderSize.Height;
        }

        var centerX = ViewportPages.CenterX(current.HorizontalOffset, PageWidth(page), width, zoom);
        var centerY = 0d;
        if (zoom > 0 && double.IsFinite(zoom) && height > 0 && double.IsFinite(height) && double.IsFinite(current.OffsetWithinPage))
        {
            centerY = (current.OffsetWithinPage + (height / 2)) / zoom;
        }

        return Position.SinglePage(page, zoom, new Point(centerX, centerY), current.HorizontalOffset);
    }

    private List<ContinuousPageItem> ItemsOf(DocumentSession session)
    {
        var items = new List<ContinuousPageItem>(session.PageCount);
        for (var index = 0; index < session.PageCount; index++)
        {
            var page = session.IdentityAt(index);
            items.Add(new ContinuousPageItem(page, session.PageSize(page)));
        }

        return items;
    }

    private Position SinglePageFromCenter(int page, double zoom, Point center)
    {
        var horizontal = LocalHorizontal(center.X, page, zoom, SingleViewportWidth());
        return Position.SinglePage(
            page,
            zoom,
            new Point(horizontal, center.Y),
            horizontal);
    }

    private double LocalHorizontal(double centerX, int page, double zoom, double viewportWidth)
    {
        var pageWidth = PageWidth(page);
        if (pageWidth <= 0 || viewportWidth <= 0)
        {
            return centerX;
        }

        return ViewportPages.CenterX(centerX, pageWidth, viewportWidth, zoom);
    }

    private double PlaceCenterX(Position position)
    {
        var pageWidth = PageWidth(position.Page);
        var viewportWidth = SingleViewportWidth();
        if (pageWidth <= 0 || viewportWidth <= 0)
        {
            return position.Center.X;
        }

        return ViewportPages.CenterX(position.HorizontalOffset, pageWidth, viewportWidth, position.Zoom);
    }

    private double PageWidth(int page)
    {
        if (_session is null || !_session.TryPageSize(page, out var size))
        {
            return 0;
        }

        return size.Width;
    }

    private double PageHeight(int page)
    {
        if (_session is null || !_session.TryPageSize(page, out var size))
        {
            return 0;
        }

        return size.Height;
    }

    private double SingleViewportWidth()
    {
        if (Page.RenderSize.Width > 0)
        {
            return Page.RenderSize.Width;
        }

        return Root.RenderSize.Width;
    }

    private double ContinuousViewportWidth()
    {
        if (Continuous.Viewport.Width > 0)
        {
            return Continuous.Viewport.Width;
        }

        if (Page.RenderSize.Width > 0)
        {
            return Page.RenderSize.Width;
        }

        return Root.RenderSize.Width;
    }

    private double ContinuousZoom()
    {
        if (_view.Zoom > 0 && double.IsFinite(_view.Zoom))
        {
            return SurfacePageView.ClampZoom(_view.Zoom);
        }

        return 1;
    }

    private static double FitZoom(Size view, Size page, FitStyle style)
    {
        if (style == FitStyle.Width)
        {
            if (page.Width <= 0 || view.Width <= 0 || !double.IsFinite(page.Width) || !double.IsFinite(view.Width))
            {
                return 0;
            }

            return SurfacePageView.ClampZoom(view.Width / page.Width);
        }

        if (page.Width <= 0 || page.Height <= 0 || view.Width <= 0 || view.Height <= 0
            || !double.IsFinite(page.Width) || !double.IsFinite(page.Height)
            || !double.IsFinite(view.Width) || !double.IsFinite(view.Height))
        {
            return 0;
        }

        return SurfacePageView.ClampZoom(Math.Min(view.Width / page.Width, view.Height / page.Height));
    }

    private double PageGap()
    {
        if (Root.TryFindResource("App.PageGap") is double local)
        {
            return local;
        }

        return Application.Current?.TryFindResource("App.PageGap") is double gap ? gap : 0;
    }

    private static double ClipDpi(double zoom)
    {
        var scale = zoom > 0 && double.IsFinite(zoom) ? zoom : 1;
        return Math.Max(BitmapDpi.Default, PdfUnits.DipPerInch * scale);
    }

    private async Task RestoreAsync(DocumentSession session, Position state)
    {
        var ready = _ready;
        await HydrateAsync(session).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        if (state.Mode == DocumentViewMode.Continuous)
        {
            if (_view.Mode != DocumentViewMode.Continuous || Continuous.Scroll.Visibility != Visibility.Visible)
            {
                await EnterContinuousAsync(session).ConfigureAwait(true);
            }

            await Root.Dispatcher.InvokeAsync(() => SetPosition(state)).Task.ConfigureAwait(true);
            await RenderVisibleClipsAsync(session).ConfigureAwait(true);
            return;
        }

        if (_view.Mode == DocumentViewMode.Continuous
            || Continuous.Scroll.Visibility == Visibility.Visible
            || Root.Children.Contains(Continuous.Scroll))
        {
            _quiet = true;
            try
            {
                ShowSinglePageSurface();
            }
            finally
            {
                _quiet = false;
            }
        }

        await PresentSingle(session, state.Page, record: false, state).ConfigureAwait(true);
    }

    private async Task PresentSingle(DocumentSession session, int page, bool record, Position? historical = null)
    {
        if (!Page.Dispatcher.CheckAccess())
        {
            await Page.Dispatcher.InvokeAsync(() => PresentSingle(session, page, record, historical)).Task.Unwrap().ConfigureAwait(true);
            return;
        }

        var outgoingSession = _session;
        var outgoingPage = _view.Page;
        var switching = !ReferenceEquals(outgoingSession, session) || outgoingPage != page || !_held.Contains(page);
        if (switching && outgoingSession is not null)
        {
            DropHeld();
        }

        Bind(session);
        SetPosition(historical ?? SinglePageFromCenter(page, _view.Zoom, _view.Center));
        if (switching)
        {
            session.Hold(page);
            _held.Add(page);
        }

        var surface = session.Page(page);
        Page.Show(surface);
        _record = record;
        PageChanged?.Invoke(this, EventArgs.Empty);
        CancelRender();
        var cancel = new CancellationTokenSource();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _render = cancel;
        _renderWork = done.Task;
        try
        {
            await FinishShowAsync(session, page, surface, cancel.Token, historical).ConfigureAwait(true);
        }
        finally
        {
            done.TrySetResult();
        }
    }

    private async Task FinishShowAsync(DocumentSession session, int page, PageSurface surface, CancellationToken cancellationToken, Position? historical)
    {
        await session.EnsureRenderedAsync(page, cancellationToken);
        if (cancellationToken.IsCancellationRequested || _view.Page != page)
        {
            return;
        }

        IReadOnlyList<PageFragment>? fragments = null;
        if (_text || HasHighlight(surface))
        {
            fragments = await session.FragmentsAsync(page);
        }

        await Page.Dispatcher.InvokeAsync(() =>
        {
            if (cancellationToken.IsCancellationRequested || _view.Page != page)
            {
                return;
            }

            if (fragments is not null)
            {
                Page.SetFragments(fragments);
            }

            Attach?.Invoke(page, surface);
            ApplyView(session, historical);
            if (_record)
            {
                History.Push(Read());
            }

        }).Task.ConfigureAwait(true);
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (_quiet)
        {
            return;
        }

        if (_session is not null && _view.Page > 0)
        {
            var position = Read();
            SetPosition(position);
            _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
        }

        History.Push(Read());
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_quiet || _session is not DocumentSession session)
        {
            return;
        }

        if (_view.Mode == DocumentViewMode.Continuous)
        {
            if (_view.Position.AnchorPage < 1)
            {
                return;
            }

            SetPosition(_view.Position);
            DiscardedTaskFault.Observe(RenderVisibleClipsAsync(session), Root.Dispatcher, Report);
            return;
        }

        if (_view.Page < 1 || _view.Zoom <= 0)
        {
            return;
        }

        SetPosition(_view.Position);
    }

    private void ApplyPosition(Position position)
    {
        var quiet = _quiet;
        _quiet = true;
        try
        {
            if (position.Mode == DocumentViewMode.Continuous)
            {
                ApplyContinuous(position);
                return;
            }

            if (position.Zoom > 0 && double.IsFinite(position.Zoom))
            {
                Page.PlaceCenter(
                    position.Zoom,
                    new Point(
                        PlaceCenterX(position),
                        position.Center.Y));
            }
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ApplyContinuous(Position position)
    {
        if (Continuous.PageIds.Count == 0)
        {
            return;
        }

        var zoom = position.Zoom > 0 && double.IsFinite(position.Zoom)
            ? SurfacePageView.ClampZoom(position.Zoom)
            : Continuous.Zoom;
        if (Continuous.Zoom != zoom)
        {
            Continuous.SetZoom(zoom);
        }

        var page = position.AnchorPage >= 1 ? position.AnchorPage : 1;
        Continuous.ScrollTo(
            ViewportPages.ViewHorizontal(
                position.HorizontalOffset,
                PageWidth(page),
                ContinuousViewportWidth(),
                zoom),
            ViewportPages.OffsetOf(
                Continuous.PageIds,
                Continuous.Sizes,
                page,
                position.OffsetWithinPage,
                zoom,
                Continuous.Gap));
    }

    private void ZoomSingle(double factor)
    {
        if (_view.Page < 1)
        {
            return;
        }

        var previous = Page.Zoom();
        var next = SurfacePageView.ClampZoom(previous * factor);
        if (next == previous)
        {
            return;
        }

        var center = Page.Center();
        SetPosition(SinglePageFromCenter(_view.Page, next, center));
        _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
        History.Push(Read());
    }

    private void Bind(DocumentSession? session)
    {
        _session = session;
        _view = session is null ? new DocumentViewState() : StateFor(session);
    }

    private DocumentViewState StateFor(DocumentSession session)
    {
        if (!_views.TryGetValue(session, out var state))
        {
            state = new DocumentViewState();
            _views.Add(session, state);
        }

        return state;
    }

    private async Task HydrateAsync(DocumentSession session)
    {
        var state = StateFor(session);
        if (!_hydrated.Add(session))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(session.Path))
        {
            await DocumentViewStore.LoadAsync(_store, _key, session.Path, state).ConfigureAwait(true);
        }
    }

    private async Task SavePendingAsync(List<(DocumentSession Session, DocumentViewState View)> pending)
    {
        await _persist.ConfigureAwait(true);
        foreach (var item in pending)
        {
            await PersistAsync(item.Session, item.View).ConfigureAwait(true);
        }
    }

    private Task PersistAsync(DocumentSession session, DocumentViewState view)
    {
        if (string.IsNullOrWhiteSpace(session.Path))
        {
            return Task.CompletedTask;
        }

        return DocumentViewStore.SaveAsync(_store, _key, session.Path, view);
    }

    private static DocumentViewState Copy(DocumentViewState view)
    {
        var copy = new DocumentViewState();
        copy.Load(view.Position, view.Snapshot());
        return copy;
    }

    private void QueuePersist(DocumentSession session, DocumentViewState view)
    {
        _persist = PersistAfterAsync(_persist, session, view);
    }

    private async Task PersistAfterAsync(Task previous, DocumentSession session, DocumentViewState view)
    {
        await previous.ConfigureAwait(true);
        await PersistAsync(session, view).ConfigureAwait(true);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        SelectionChanged?.Invoke(sender, e);
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        DrawCaptureLost?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        EditorEscape?.Invoke(this, EventArgs.Empty);
    }

    private void OnPreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_quiet || SessionOf(Tabs.SelectedItem) is not DocumentSession session)
        {
            return;
        }

        Activated?.Invoke(this, EventArgs.Empty);
        Select(session);
    }

    private void OnTabPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (CloseButtonFrom(e.OriginalSource as DependencyObject) is not null)
        {
            if (SessionFrom(e.OriginalSource as DependencyObject) is DocumentSession closing)
            {
                TabClosed?.Invoke(this, closing);
            }

            e.Handled = true;
            return;
        }

        if (SessionFrom(e.OriginalSource as DependencyObject) is null)
        {
            return;
        }

        Activated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTabButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button || SessionFrom(e.OriginalSource as DependencyObject) is not DocumentSession session)
        {
            return;
        }

        TabClosed?.Invoke(this, session);
        e.Handled = true;
    }

    private void OnTabsLoaded(object sender, RoutedEventArgs e)
    {
        RefreshTabs();
    }

    private static bool HasHighlight(PageSurface surface)
    {
        foreach (var item in surface.Layer.Items)
        {
            if (item is HighlightMarkup)
            {
                return true;
            }
        }

        return false;
    }

    private void SupplyText()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        DiscardedTaskFault.Observe(SupplyTextAsync(), Root.Dispatcher, Report);
    }

    private async Task SupplyTextAsync()
    {
        if (_session is null || _view.Page < 1)
        {
            return;
        }

        var pageFragments = await _session.FragmentsAsync(_view.Page);
        await Page.Dispatcher.InvokeAsync(() => Page.SetFragments(pageFragments)).Task.ConfigureAwait(true);
    }

    private void CancelRender()
    {
        if (_render is null)
        {
            return;
        }

        var cancel = _render;
        var work = _renderWork;
        _render = null;
        cancel.Cancel();
        CancellationTokenDispose.After(work, cancel);
    }

    private void DropHeld()
    {
        if (_session is null)
        {
            return;
        }

        foreach (var page in _held.ToArray())
        {
            DropHeld(page);
        }

        _held.Clear();
    }

    private void DropHeld(int page)
    {
        if (_session is null)
        {
            return;
        }

        _session.Drop(page);
        _session.Abandon(page);
        _held.Remove(page);
    }

    private static void Place(Grid root, SurfacePageView page, TabControl tabs)
    {
        root.RowDefinitions.Clear();
        root.ColumnDefinitions.Clear();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        if (!root.Children.Contains(tabs))
        {
            root.Children.Insert(0, tabs);
        }

        Grid.SetRow(tabs, 0);
        Grid.SetColumn(tabs, 0);
        foreach (UIElement child in root.Children)
        {
            if (ReferenceEquals(child, tabs))
            {
                continue;
            }

            Grid.SetRow(child, 1);
            Grid.SetColumn(child, 0);
        }
    }

    private static TabControl CreateTabs()
    {
        var tabs = new TabControl();
        tabs.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/PdfViewer;component/Surface/DocumentTabs.xaml", UriKind.Relative)
        });
        tabs.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabControl");
        return tabs;
    }

    private void AddTabItem(DocumentSession session)
    {
        var item = new TabItem
        {
            Header = session,
            Tag = session
        };
        item.Loaded += OnTabItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Add(item);
            item.SetResourceReference(FrameworkElement.StyleProperty, "DocumentTabItem");
            ApplyTabHeight(item);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void RemoveTabItem(DocumentSession session)
    {
        if (FindTab(session) is not TabItem item)
        {
            return;
        }

        item.Loaded -= OnTabItemLoaded;
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Remove(item);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ClearTabs()
    {
        foreach (var item in TabItems())
        {
            item.Loaded -= OnTabItemLoaded;
        }

        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.Items.Clear();
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private void ActivateTab(DocumentSession? session)
    {
        var quiet = _quiet;
        _quiet = true;
        try
        {
            Tabs.SelectedItem = session is null ? null : FindTab(session);
        }
        finally
        {
            _quiet = quiet;
        }
    }

    private TabItem? FindTab(DocumentSession session)
    {
        foreach (var item in TabItems())
        {
            if (ReferenceEquals(item.Tag, session))
            {
                return item;
            }
        }

        return null;
    }

    private IEnumerable<TabItem> TabItems()
    {
        foreach (var entry in Tabs.Items)
        {
            if (entry is TabItem item)
            {
                yield return item;
            }
        }
    }

    private void OnTabItemLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TabItem item)
        {
            item.ApplyTemplate();
            ApplyTabHeight(item);
        }
    }

    private void ApplyTabHeight(TabItem item)
    {
        if (Theme("App.NavControlHeight") is double height && Theme("App.BarPadding") is Thickness padding)
        {
            item.Height = height + padding.Top + padding.Bottom;
        }
    }

    private static DocumentSession? SessionOf(object? entry)
    {
        return entry is TabItem item ? item.Tag as DocumentSession : null;
    }

    private enum FitStyle
    {
        Width,
        Both
    }

    private static DocumentSession? SessionFrom(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is TabItem item)
            {
                return item.Tag as DocumentSession;
            }

            if (source is TabControl)
            {
                return null;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    private static Button? CloseButtonFrom(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is Button button)
            {
                return button;
            }

            if (source is TabItem or TabControl)
            {
                return null;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return null;
    }

    private object? Theme(string key)
    {
        if (Tabs.TryFindResource(key) is object local)
        {
            return local;
        }

        return Application.Current?.TryFindResource(key);
    }
}
