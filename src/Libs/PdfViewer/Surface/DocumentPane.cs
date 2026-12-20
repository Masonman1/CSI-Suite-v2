using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class DocumentPane
{
    private readonly Dictionary<int, PageViewState> _memory = [];
    private DocumentSession? _session;
    private CancellationTokenSource? _render;
    private bool _quiet;
    private bool _hand;
    private bool _select;
    private bool _text;
    private bool _zoomTool;
    private bool _space;
    private int _page;

    public DocumentPane(Grid root, SurfacePageView page)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(page);
        Root = root;
        Page = page;
        Page.ViewChanged += OnViewChanged;
        Page.SelectionChanged += OnSelectionChanged;
        Page.DrawCaptureLost += OnDrawCaptureLost;
        Page.EditorEscape += OnEditorEscape;
        Page.PreviewMouseDown += OnPreviewMouseDown;
    }

    public Grid Root { get; }

    public SurfacePageView Page { get; }

    public ViewHistory History { get; } = new();

    public int Number => _page;

    public Task Ready { get; private set; } = Task.CompletedTask;

    public bool IsEditing => Page.IsEditing;

    public void CommitOpenEditor()
    {
        Page.CommitOpenEditor();
    }

    public Action<int, PageSurface>? Attach { get; set; }

    public event EventHandler? Activated;

    public event EventHandler? PageChanged;

    public event EventHandler? SelectionChanged;

    public event EventHandler? DrawCaptureLost;

    public event EventHandler? EditorEscape;

    public void Reset()
    {
        _quiet = true;
        CancelRender();
        DropHeld();
        _session = null;
        _page = 0;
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
        PresentSingle(session, page, record);
    }

    public void Restore(DocumentSession session, PageViewState state)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        _quiet = true;
        _memory[state.Page] = state;
        PresentSingle(session, state.Page, record: false);
        _quiet = false;
    }

    public void ShowFitted(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_page < 1)
        {
            return;
        }

        _session = session;
        var view = Page.RenderSize;
        if (view.Width <= 0 || view.Height <= 0)
        {
            view = Root.RenderSize;
        }

        Page.Fit(session.PageSize(_page), view);
    }

    public void ZoomIn()
    {
        Page.ZoomIn();
    }

    public void ZoomOut()
    {
        Page.ZoomOut();
    }

    public void FitWidth(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Page.FitWidth();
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
        if (_session is null || _page < 1)
        {
            return;
        }

        Attach?.Invoke(_page, _session.Page(_page));
    }

    public string SelectedText()
    {
        return Page.SelectedText;
    }

    public void FocusPage()
    {
        Page.Focus();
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
        if (_text || HasHighlight(surface))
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
        if (_page < 1)
        {
            return;
        }

        var camera = Page.Camera();
        _memory[_page] = new PageViewState(_page, camera.Zoom, camera.PanX, camera.PanY);
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        if (_quiet)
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

        var pageFragments = await _session.FragmentsAsync(_page);
        await Page.Dispatcher.InvokeAsync(() => Page.SetFragments(pageFragments)).Task.ConfigureAwait(true);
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

        if (_page > 0)
        {
            _session.Drop(_page);
        }
    }
}
