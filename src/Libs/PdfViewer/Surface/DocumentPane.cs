#if DEBUG
using System.Diagnostics;
#endif
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using Common.UI;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<DocumentSession, DocumentViewState> _views = [];
    private readonly HashSet<DocumentSession> _hydrated = [];
    private readonly DocumentViewPersistence _persistence;
    private DocumentViewState _view = new();
    private DocumentSession? _session;
    private CancellationTokenSource? _render;
    private Task _renderWork = Task.CompletedTask;
    private Task _persist = Task.CompletedTask;
    private readonly HashSet<int> _held = [];
    private bool _hand;
    private bool _select;
    private bool _text;
    private bool _zoomTool;
    private bool _space;
    private bool _record;
    private bool _holdingPageChanged;
    private bool _continuousResizeQueued;
    private int _ready;
    internal Func<DocumentViewMode>? ReadPresentation { get; set; }

    public DocumentPane(Grid root, SurfacePageView page, DocumentViewPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(persistence);
        Root = root;
        Continuous = new ContinuousPresentation();
        Single = new SinglePagePresentation(page, root);
        _persistence = persistence;
        Strip = new DocumentTabStrip();
        Place(root, page, Strip.Control);
        Strip.Selected += OnStripSelected;
        Strip.Closed += OnStripClosed;
        Strip.Activated += OnStripActivated;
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

    public SurfacePageView Page => Single.Page;

    private SinglePagePresentation Single { get; }

    private ContinuousPresentation Continuous { get; }

    private DocumentTabStrip Strip { get; }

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

    public event EventHandler? ViewChanged;

    public event EventHandler? SelectionChanged;

    public event EventHandler? DrawCaptureLost;

    public event EventHandler? EditorEscape;

    public event EventHandler? SessionChanged;

    public event EventHandler<DocumentSession>? TabClosed;

    public void Reset()
    {
        Strip.BeginQuiet();
        try
        {
            CancelRender();
            DropHeld();
            Remember();
            Bind(null);
            _record = false;
            History.Clear();
            _views.Clear();
            _hydrated.Clear();
            _view.Clear();
            Strip.Clear();
            Page.Clear();
            Continuous.Hide();
            Root.Children.Remove(Continuous.Scroll);
            Single.Reveal();
            Strip.Activate(null);
            _ready++;
            Ready = Task.CompletedTask;
        }
        finally
        {
            Strip.EndQuiet();
        }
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
        var horizontal = Single.LocalHorizontal(center.X, PageWidth(_view.Page), zoom, Single.ViewportWidth());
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

        _holdingPageChanged = true;
        SetMode(session, _view.Mode == DocumentViewMode.Continuous
            ? DocumentViewMode.SinglePage
            : DocumentViewMode.Continuous);
        Ready = FinishViewChangeAsync(Ready, FocusPage);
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

    private async Task FinishViewChangeAsync(Task applying, Action? finished)
    {
        ArgumentNullException.ThrowIfNull(applying);
        try
        {
            await applying.ConfigureAwait(true);
        }
        finally
        {
            _holdingPageChanged = false;
        }

        if (!Root.Dispatcher.CheckAccess())
        {
            await Root.Dispatcher.InvokeAsync(() =>
            {
                finished?.Invoke();
                RaisePageChanged();
            }).Task.ConfigureAwait(true);
            return;
        }

        finished?.Invoke();
        RaisePageChanged();
    }

    public void AddTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Strip.Add(session);
    }

    public bool HasTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return Strip.Has(session);
    }

    public int TabCount()
    {
        return Strip.Count;
    }

    public DocumentSession? SessionAt(int index)
    {
        return Strip.SessionAt(index);
    }

    public void Select(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!Strip.Has(session))
        {
            Strip.Add(session);
        }

        if (ReferenceEquals(_session, session) && _view.Page > 0)
        {
            Strip.Activate(session);
            return;
        }

        var outgoing = _session;
        Remember();
        if (outgoing is not null && !ReferenceEquals(outgoing, session))
        {
            LeaveSession();
        }

        Bind(session);
        Strip.Activate(session);
        SessionChanged?.Invoke(this, EventArgs.Empty);
        _ready++;
        Ready = SelectAsync(session, outgoing);
    }

    internal void RefreshPages()
    {
        if (_session is not DocumentSession session || _view.Page < 1)
        {
            return;
        }

        Ready = RefreshAfterAsync(Ready, session);
    }

    private async Task RefreshAfterAsync(Task pending, DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(session);
        await pending.ConfigureAwait(true);
        if (!ReferenceEquals(_session, session) || _view.Page < 1)
        {
            return;
        }

        if (_view.Mode == DocumentViewMode.Continuous)
        {
            Continuous.ClearShown();
            await RenderVisibleClipsAsync(session).ConfigureAwait(true);
            return;
        }

        await Present(session, _view.Page, record: false).ConfigureAwait(true);
    }

    public void Show(DocumentSession session, int page, bool record)
    {
#if DEBUG
        var clock = session?.StepSink is null ? null : Stopwatch.StartNew();
#endif
        ArgumentNullException.ThrowIfNull(session);
        if (page < 1 || page > session.PageCount)
        {
            return;
        }

        if (_session is not null && !ReferenceEquals(_session, session))
        {
            LeaveSession();
        }

        Bind(session);
        _ready++;
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("DocumentPane.Show assign", clock.Elapsed.TotalMilliseconds);
            clock.Restart();
        }
#endif
        if (Presentation() == DocumentViewMode.Continuous)
        {
            Ready = ShowContinuousAsync(session, page, record);
            Strip.Activate(session);
            return;
        }

        if (_hydrated.Contains(session))
        {
            Ready = Present(session, page, record);
        }
        else
        {
            Ready = ShowAsync(session, page, record);
        }

#if DEBUG
        if (clock is not null)
        {
            clock.Restart();
        }
#endif
        Strip.Activate(session);
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("Strip.Activate", clock.Elapsed.TotalMilliseconds);
        }
#endif
    }

    public void Restore(DocumentSession session, Position state)
    {
        ArgumentNullException.ThrowIfNull(session);
        Bind(session);
        _ready++;
        Ready = RestoreAsync(session, state);
        Strip.Activate(session);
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
            SetPosition(Single.FromCenter(saved.Page, saved.Scale, saved.Center, PageWidth(saved.Page)));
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
            _holdingPageChanged = true;
            if (!FitContinuousWidth(session))
            {
                _holdingPageChanged = false;
                return;
            }

            Ready = FinishViewChangeAsync(Ready, finished: null);
            return;
        }

        if (Single.FitWidth(_view.Page, session.PageSize(_view.Page)) is not Position position)
        {
            return;
        }

        _holdingPageChanged = true;
        SetPosition(position);
        _view.Write(new PageViewState(_view.Page, position.Zoom, Page.Center()));
        History.Push(Read());
        Ready = FinishViewChangeAsync(Task.CompletedTask, finished: null);
    }

    public void ShowOneFullPage()
    {
        if (_session is not DocumentSession session)
        {
            return;
        }

        _holdingPageChanged = true;
        if (_view.Mode == DocumentViewMode.Continuous)
        {
            if (!FitContinuousWidth(session))
            {
                _holdingPageChanged = false;
                return;
            }

            Ready = FinishViewChangeAsync(Ready, FocusPage);
            return;
        }

        Ready = FinishViewChangeAsync(Ready, () =>
        {
            if (_session is DocumentSession current)
            {
                ShowFitted(current);
            }

            FocusPage();
        });
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_view.Page < 1)
        {
            return;
        }

        Bind(session);
        if (Single.ShowFitted(_view.Page, session.PageSize(_view.Page)) is not Position position)
        {
            return;
        }

        SetPosition(position);
        _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
        History.Push(Read());
        RaiseViewChanged();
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

    internal void SetFragments(IReadOnlyList<PageFragment> fragments)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        Page.SetFragments(fragments);
        if (_session is null || _view.Mode != DocumentViewMode.Continuous || _view.Page < 1)
        {
            return;
        }

        Continuous.SetFragments(_view.Page, fragments);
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
        Strip.Drop(session);
        if (ReferenceEquals(_session, session))
        {
            CancelRender();
            ShowSinglePageSurface();
            Bind(null);
            History.Clear();
            Page.Clear();
            Strip.Activate(null);
        }
    }

    private async Task SelectAsync(DocumentSession session, DocumentSession? outgoing)
    {
        var ready = _ready;
        if (outgoing is not null && _views.TryGetValue(outgoing, out var previous))
        {
            await _persistence.SaveAsync(outgoing.Path, previous).ConfigureAwait(true);
        }

        await HydrateAsync(session).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        var saved = StateFor(session);
        if (Presentation() == DocumentViewMode.Continuous && saved.Page >= 1 && saved.Page <= session.PageCount)
        {
            await EnterContinuousAsync(session).ConfigureAwait(true);
            await Root.Dispatcher.InvokeAsync(() =>
            {
                Strip.Activate(session);
                SessionChanged?.Invoke(this, EventArgs.Empty);
            }).Task.ConfigureAwait(true);
            return;
        }

        if (saved.Page >= 1 && saved.Page <= session.PageCount && saved.TryGet(saved.Page, out var state))
        {
            await Present(
                session,
                state.Page,
                record: false,
                Single.FromCenter(state.Page, state.Scale, state.Center, PageWidth(state.Page))).ConfigureAwait(true);
            await Root.Dispatcher.InvokeAsync(() =>
            {
                Strip.Activate(session);
                SessionChanged?.Invoke(this, EventArgs.Empty);
            }).Task.ConfigureAwait(true);
            return;
        }

        await Present(session, 1, record: true).ConfigureAwait(true);
        await Root.Dispatcher.InvokeAsync(() =>
        {
            Strip.Activate(session);
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }).Task.ConfigureAwait(true);
    }

    private async Task ShowAsync(DocumentSession session, int page, bool record)
    {
        var ready = _ready;
#if DEBUG
        var clock = session.StepSink is null ? null : Stopwatch.StartNew();
#endif
        await HydrateAsync(session).ConfigureAwait(true);
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("HydrateAsync", clock.Elapsed.TotalMilliseconds);
        }
#endif
        if (ready != _ready)
        {
            return;
        }

        if (Presentation() == DocumentViewMode.Continuous)
        {
            await ShowContinuousAsync(session, page, record).ConfigureAwait(true);
            return;
        }

        await Present(session, page, record).ConfigureAwait(true);
    }

    private async Task Present(DocumentSession session, int page, bool record, Position? historical = null)
    {
        if (!Page.Dispatcher.CheckAccess())
        {
            await Page.Dispatcher.InvokeAsync(() => Present(session, page, record, historical)).Task.Unwrap().ConfigureAwait(true);
            return;
        }

#if DEBUG
        var clock = session.StepSink is null ? null : Stopwatch.StartNew();
#endif
        var outgoingSession = _session;
        var outgoingPage = _view.Page;
        var switching = !ReferenceEquals(outgoingSession, session) || outgoingPage != page || !_held.Contains(page);
        if (switching && outgoingSession is not null)
        {
            DropHeld();
        }

        Bind(session);
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("Present bind", clock.Elapsed.TotalMilliseconds);
            clock.Restart();
        }
#endif
        SetPosition(historical ?? Single.FromCenter(page, _view.Zoom, _view.Center, PageWidth(page)));
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("Present SetPosition", clock.Elapsed.TotalMilliseconds);
            clock.Restart();
        }
#endif
        if (switching)
        {
            Hold(page);
        }

        var surface = session.Page(page);
        Single.Show(surface);
        _record = record;
        RaisePageChanged();
        var render = BeginRender();
#if DEBUG
        if (clock is not null)
        {
            clock.Stop();
            session.StepSink?.Invoke("Present surface setup", clock.Elapsed.TotalMilliseconds);
        }
#endif
        try
        {
            if (!surface.IsRendered && !session.TryPageSize(page, out _))
            {
                await session.EnsureSizeAsync(page, render.Token).ConfigureAwait(true);
                await Page.Dispatcher.InvokeAsync(() =>
                {
                    if (render.Token.IsCancellationRequested || _view.Page != page)
                    {
                        return;
                    }

                    surface = session.Page(page);
                    Single.Show(surface);
                }).Task.ConfigureAwait(true);
                if (render.Token.IsCancellationRequested || _view.Page != page)
                {
                    return;
                }
            }

            await session.EnsureRenderedAsync(page, render.Token).ConfigureAwait(true);
            if (render.Token.IsCancellationRequested || _view.Page != page)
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
                if (render.Token.IsCancellationRequested || _view.Page != page)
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

                RaiseViewChanged();
            }).Task.ConfigureAwait(true);
        }
        finally
        {
            EndRender(render.Signal);
        }
    }

    private async Task EnterContinuousAsync(DocumentSession session)
    {
        var ready = _ready;
        await HydrateAsync(session).ConfigureAwait(true);
        var showing = _view.Page >= 1 ? _view.Page : 1;
        await session.EnsureSizeAsync(showing).ConfigureAwait(true);
        if (ready != _ready)
        {
            return;
        }

        await Root.Dispatcher.InvokeAsync(() =>
        {
            Strip.BeginQuiet();
            try
            {
                DropHeld();
                if (!Root.Children.Contains(Continuous.Scroll))
                {
                    Root.Children.Add(Continuous.Scroll);
                    Grid.SetRow(Continuous.Scroll, 1);
                }

                Single.Hide();
                Continuous.Show(session, ContinuousZoomFromView(), PageGap());
                Root.UpdateLayout();
                Continuous.Scroll.UpdateLayout();
                var position = ContinuousPosition();
                SetPosition(position);
                RaisePageChanged();
            }
            finally
            {
                Strip.EndQuiet();
            }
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
            RaisePageChanged();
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

        CancelRender();
        Strip.BeginQuiet();
        try
        {
            ShowSinglePageSurface();
            var page = position?.Page ?? (_view.Page >= 1 ? _view.Page : 1);
            Ready = Present(session, page, record: false, position);
            if (position is { } converted)
            {
                _view.Write(new PageViewState(converted.Page, converted.Zoom, converted.Center));
            }
        }
        finally
        {
            Strip.EndQuiet();
        }
    }

    private void LeaveSession()
    {
        if (ShowsContinuous())
        {
            ShowSinglePageSurface();
            return;
        }

        DropHolds();
    }

    private bool ShowsContinuous()
    {
        return _view.Mode == DocumentViewMode.Continuous
            || Continuous.Scroll.Visibility == Visibility.Visible
            || Root.Children.Contains(Continuous.Scroll);
    }

    private void ShowSinglePageSurface()
    {
        Strip.BeginQuiet();
        try
        {
            Continuous.Hide();
            DropHeld();
            Root.Children.Remove(Continuous.Scroll);
            Single.Reveal();
        }
        finally
        {
            Strip.EndQuiet();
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

    private bool FitContinuousWidth(DocumentSession session)
    {
        if (_view.Page < 1)
        {
            return false;
        }

        var zoom = SinglePagePresentation.FitZoom(Continuous.Viewport, session.PageSize(_view.Page), SinglePagePresentation.FitStyle.Width);
        if (zoom <= 0)
        {
            return false;
        }

        var anchorPage = _view.Position.AnchorPage >= 1 ? _view.Position.AnchorPage : Continuous.CurrentPage();
        SetPosition(Position.Continuous(anchorPage, zoom, 0, 0));
        Ready = RenderVisibleClipsAsync(session);
        return true;
    }

    private void OnContinuousViewport(object? sender, EventArgs e)
    {
        if (Strip.Quiet || _session is null || _view.Mode != DocumentViewMode.Continuous)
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
            RaisePageChanged();
        }

        DiscardedTaskFault.Observe(RenderVisibleClipsAsync(_session), Root.Dispatcher, Report);
    }

    private async Task RenderVisibleClipsAsync(DocumentSession session)
    {
        var render = BeginRender();
        try
        {
            await MeasureVisibleSizesAsync(session, render.Token).ConfigureAwait(true);
            if (render.Token.IsCancellationRequested)
            {
                return;
            }

            IReadOnlyList<PageClip> clips = [];
            await Root.Dispatcher.InvokeAsync(() =>
            {
                if (!ContinuousRenderReady(render.Token))
                {
                    return;
                }

                clips = Continuous.VisibleClips();
                HoldVisible(clips);
            }).Task.ConfigureAwait(true);
            var dpi = ClipDpi(Continuous.Zoom);
            foreach (var clip in clips)
            {
                if (render.Token.IsCancellationRequested)
                {
                    return;
                }

                var image = await session.EnsureContinuousPageAsync(clip.Page, clip.Bounds, dpi, render.Token).ConfigureAwait(true);
                if (render.Token.IsCancellationRequested)
                {
                    return;
                }

                var highlighted = false;
                await Root.Dispatcher.InvokeAsync(() =>
                {
                    highlighted = HasHighlight(session.Page(clip.Page));
                }).Task.ConfigureAwait(true);
                if (highlighted)
                {
                    await SupplyContinuousTextAsync(session, clip.Page, render.Token).ConfigureAwait(true);
                    if (render.Token.IsCancellationRequested)
                    {
                        return;
                    }
                }

                await Root.Dispatcher.InvokeAsync(() =>
                {
                    if (!highlighted || image is null)
                    {
                        Continuous.ApplySurface(clip.Page, session.Page(clip.Page));
                    }

                    if (image is PageClipImage rendered)
                    {
                        Continuous.ApplyClip(rendered);
                    }
                }).Task.ConfigureAwait(true);
            }
        }
        finally
        {
            EndRender(render.Signal);
        }
    }

    private async Task MeasureVisibleSizesAsync(DocumentSession session, CancellationToken cancellationToken)
    {
        for (var pass = 0; pass < session.PageCount; pass++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            await ApplyContinuousSizesAsync(session, cancellationToken).ConfigureAwait(true);
            var missing = new List<int>();
            await Root.Dispatcher.InvokeAsync(() =>
            {
                if (!ContinuousRenderReady(cancellationToken) || !ReferenceEquals(_session, session))
                {
                    return;
                }

                foreach (var clip in Continuous.VisibleClips())
                {
                    if (!session.TryPageSize(clip.Page, out _))
                    {
                        missing.Add(clip.Page);
                    }
                }
            }).Task.ConfigureAwait(true);
            if (missing.Count == 0)
            {
                return;
            }

            foreach (var page in missing)
            {
                await session.EnsureSizeAsync(page, cancellationToken).ConfigureAwait(true);
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }

        await ApplyContinuousSizesAsync(session, cancellationToken).ConfigureAwait(true);
    }

    private async Task ApplyContinuousSizesAsync(DocumentSession session, CancellationToken cancellationToken)
    {
        await Root.Dispatcher.InvokeAsync(() =>
        {
            if (!ContinuousRenderReady(cancellationToken) || !ReferenceEquals(_session, session) || session.PageCount < 1)
            {
                return;
            }

            if (Continuous.ApplySizes(session) && _view.Position.AnchorPage >= 1)
            {
                SetPosition(_view.Position);
            }
        }).Task.ConfigureAwait(true);
    }

    private bool ContinuousRenderReady(CancellationToken cancellationToken)
    {
        return !cancellationToken.IsCancellationRequested
            && _session is not null
            && _view.Mode == DocumentViewMode.Continuous
            && Continuous.Scroll.Visibility == Visibility.Visible;
    }

    private void HoldVisible(IReadOnlyList<PageClip> clips)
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
            Hold(page);
        }
    }

    private Position ContinuousPosition()
    {
        var current = _view.Position;
        if (current.Mode == DocumentViewMode.Continuous && current.AnchorPage >= 1)
        {
            var storedZoom = current.Zoom > 0 && double.IsFinite(current.Zoom)
                ? SurfacePageView.ClampZoom(current.Zoom)
                : ContinuousZoomFromView();
            return Position.Continuous(
                current.AnchorPage,
                storedZoom,
                current.OffsetWithinPage,
                current.HorizontalOffset);
        }

        var page = current.Page >= 1 ? current.Page : 1;
        var zoom = ContinuousZoomFromView();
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

    private double ContinuousZoomFromView()
    {
        if (_view.Zoom > 0 && double.IsFinite(_view.Zoom))
        {
            return SurfacePageView.ClampZoom(_view.Zoom);
        }

        return 1;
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

        var presentation = ReadPresentation?.Invoke() ?? state.Mode;
        if (presentation == DocumentViewMode.Continuous)
        {
            if (_view.Mode != DocumentViewMode.Continuous || Continuous.Scroll.Visibility != Visibility.Visible)
            {
                await EnterContinuousAsync(session).ConfigureAwait(true);
            }

            var continuous = ConvertPosition(state, DocumentViewMode.Continuous);
            var restorePage = continuous.AnchorPage >= 1 ? continuous.AnchorPage : 1;
            await session.EnsureSizeAsync(restorePage).ConfigureAwait(true);
            if (ready != _ready)
            {
                return;
            }

            await Root.Dispatcher.InvokeAsync(() => SetPosition(continuous)).Task.ConfigureAwait(true);
            await RenderVisibleClipsAsync(session).ConfigureAwait(true);
            return;
        }

        if (ShowsContinuous())
        {
            Strip.BeginQuiet();
            try
            {
                ShowSinglePageSurface();
            }
            finally
            {
                Strip.EndQuiet();
            }
        }

        var single = ConvertPosition(state, DocumentViewMode.SinglePage);
        await Present(session, single.Page, record: false, single).ConfigureAwait(true);
    }

    private Position ConvertPosition(Position state, DocumentViewMode mode)
    {
        if (state.Mode == mode)
        {
            return state;
        }

        var page = state.Page >= 1 ? state.Page : 1;
        var zoom = state.Zoom > 0 && double.IsFinite(state.Zoom) ? state.Zoom : 1;
        if (mode == DocumentViewMode.Continuous)
        {
            return Position.Continuous(page, zoom, 0, state.HorizontalOffset);
        }

        return Single.FromCenter(page, zoom, state.Center, PageWidth(page));
    }

    private DocumentViewMode Presentation()
    {
        return ReadPresentation?.Invoke() ?? _view.Mode;
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (Strip.Quiet)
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
        RaiseViewChanged();
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (Strip.Quiet || _session is null)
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
            QueueContinuousResizeRender();
            return;
        }

        if (_view.Page < 1 || _view.Zoom <= 0)
        {
            return;
        }

        SetPosition(_view.Position);
        RaiseViewChanged();
    }

    private void QueueContinuousResizeRender()
    {
        if (_continuousResizeQueued)
        {
            return;
        }

        _continuousResizeQueued = true;
        Root.Dispatcher.BeginInvoke(RenderContinuousResize);
    }

    private void RenderContinuousResize()
    {
        _continuousResizeQueued = false;
        if (Strip.Quiet || _session is not DocumentSession session || _view.Mode != DocumentViewMode.Continuous)
        {
            return;
        }

        if (_view.Position.AnchorPage < 1)
        {
            return;
        }

        DiscardedTaskFault.Observe(RenderVisibleClipsAsync(session), Root.Dispatcher, Report);
    }

    private void ApplyPosition(Position position)
    {
        Strip.BeginQuiet();
        try
        {
            if (position.Mode == DocumentViewMode.Continuous)
            {
                Continuous.ScrollToAnchor(position, ContinuousViewportWidth());
                return;
            }

            Single.Place(position, PageWidth(position.Page));
        }
        finally
        {
            Strip.EndQuiet();
        }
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
        SetPosition(Single.FromCenter(_view.Page, next, center, PageWidth(_view.Page)));

        _view.Write(new PageViewState(_view.Position.Page, _view.Position.Zoom, _view.Position.Center));
        History.Push(Read());
        RaiseViewChanged();
    }

    private void Bind(DocumentSession? session)
    {
        if (!ReferenceEquals(_session, session))
        {
            if (_session is not null)
            {
                _session.MarkupChanged -= OnMarkupChanged;
            }

            if (session is not null)
            {
                session.MarkupChanged += OnMarkupChanged;
            }
        }

        _session = session;
        _view = session is null ? new DocumentViewState() : StateFor(session);
    }

    private void OnMarkupChanged(int page)
    {
        if (_session is not DocumentSession session
            || _view.Mode != DocumentViewMode.Continuous
            || !_held.Contains(page)
            || !HasHighlight(session.Page(page)))
        {
            return;
        }

        DiscardedTaskFault.Observe(SupplyContinuousTextAsync(session, page, CancellationToken.None), Root.Dispatcher, Report);
    }

    private (CancellationToken Token, TaskCompletionSource Signal) BeginRender()
    {
        CancelRender();
        var cancel = new CancellationTokenSource();
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _render = cancel;
        _renderWork = signal.Task;
        return (cancel.Token, signal);
    }

    private void EndRender(TaskCompletionSource signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        signal.TrySetResult();
    }

    private void Hold(int page)
    {
        if (_session is null)
        {
            return;
        }

        if (_held.Add(page))
        {
            _session.Hold(page);
        }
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

        await _persistence.LoadAsync(session.Path, state).ConfigureAwait(true);
        if (ReadPresentation?.Invoke() is DocumentViewMode presentation && state.Mode != presentation)
        {
            state.SetPosition(ConvertPosition(state.Position, presentation));
        }
    }

    private async Task SavePendingAsync(List<(DocumentSession Session, DocumentViewState View)> pending)
    {
        await _persist.ConfigureAwait(true);
        foreach (var item in pending)
        {
            await _persistence.SaveAsync(item.Session.Path, item.View).ConfigureAwait(true);
        }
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
        await _persistence.SaveAsync(session.Path, view).ConfigureAwait(true);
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

    private void OnStripSelected(object? sender, DocumentSession session)
    {
        Select(session);
    }

    private void OnStripClosed(object? sender, DocumentSession session)
    {
        if (!Strip.Has(session))
        {
            return;
        }

        var showing = ReferenceEquals(_session, session);
        Strip.Drop(session);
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
        if (showing)
        {
            CancelRender();
            ShowSinglePageSurface();
            Bind(null);
            History.Clear();
            Page.Clear();
            if (Strip.SessionAt(0) is DocumentSession next)
            {
                TabClosed?.Invoke(this, session);
                if (_session is null)
                {
                    Select(next);
                }

                return;
            }

            Strip.Activate(null);
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }

        TabClosed?.Invoke(this, session);
    }

    private void OnStripActivated(object? sender, EventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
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

    private int[] DropHolds()
    {
        if (_session is null)
        {
            return [];
        }

        var pages = _held.ToArray();
        foreach (var page in pages)
        {
            _session.Drop(page);
        }

        _held.Clear();
        return pages;
    }

    private void DropHeld()
    {
        var pages = DropHolds();
        if (_session is null)
        {
            return;
        }

        foreach (var page in pages)
        {
            _session.Abandon(page);
        }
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

    private async Task SupplyContinuousTextAsync(DocumentSession session, int page, CancellationToken cancellationToken)
    {
        await session.EnsureRenderedAsync(page, cancellationToken).ConfigureAwait(true);
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var fragments = await session.FragmentsAsync(page).ConfigureAwait(true);
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        await Root.Dispatcher.InvokeAsync(() =>
        {
            if (_session is null
                || !ReferenceEquals(_session, session)
                || _view.Mode != DocumentViewMode.Continuous
                || !_held.Contains(page))
            {
                return;
            }

            Continuous.ApplySurface(page, session.Page(page));
            Continuous.SetFragments(page, fragments);
        }).Task.ConfigureAwait(true);
    }

    private void RaisePageChanged()
    {
        if (_holdingPageChanged)
        {
            return;
        }

        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseViewChanged()
    {
        ViewChanged?.Invoke(this, EventArgs.Empty);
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
}
