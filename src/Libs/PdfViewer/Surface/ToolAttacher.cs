using System.Windows.Threading;
using Common.UI;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class ToolAttacher
{
    private readonly Dispatcher _dispatcher;
    private readonly ToolSwitch _tools;
    private readonly DocumentPaneLayout _layout;
    private readonly Func<StampSource?> _stamp;
    private readonly Action<string> _report;
    private readonly List<DocumentPane> _panes = [];
    private bool _idle;
    private bool _exiting;
    private bool _keepBox;

    public ToolAttacher(
        Dispatcher dispatcher,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        Func<StampSource?> stamp,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(stamp);
        ArgumentNullException.ThrowIfNull(report);
        _dispatcher = dispatcher;
        _tools = tools;
        _layout = layout;
        _stamp = stamp;
        _report = report;
    }

    internal void Subscribe()
    {
        _tools.Switched += OnSwitched;
        _tools.ExitedToIdle += OnExitedToIdle;
        _layout.PaneOpened += SubscribePane;
        _layout.PaneClosed += UnsubscribePane;
        _layout.SplitChanged += OnSplitChanged;
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnSwitched;
        _tools.ExitedToIdle -= OnExitedToIdle;
        _layout.PaneOpened -= SubscribePane;
        _layout.PaneClosed -= UnsubscribePane;
        _layout.SplitChanged -= OnSplitChanged;
        foreach (var pane in _panes.ToArray())
        {
            UnsubscribePane(pane);
        }
    }

    internal void AttachTool()
    {
        _idle = false;
        _layout.AttachShown();
    }

    internal bool CancelPendingStroke()
    {
        if (!StrokeToolActive())
        {
            return false;
        }

        return _layout.CurrentPage() is PageSurface page && page.Cancel();
    }

    private void OnSwitched(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _idle = false;
        ApplyInteraction(snapshot.Kind);
        AttachTool();
    }

    private void OnExitedToIdle(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ExitToIdle(snapshot.Kind);
    }

    private void OnSplitChanged(object? sender, EventArgs e)
    {
        ApplyInteraction(_tools.Kind);
    }

    private void ExitToIdle(SurfaceToolKind kind)
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        try
        {
            var keepSelection = KeepsCommittedMarkup(kind);
            CommitOpenEditor();
            CancelActiveTool();
            StopActiveTool();
            if (!keepSelection)
            {
                ClearSelection();
            }

            _idle = true;
            _tools.Release();
            ApplyInteraction(kind);
        }
        finally
        {
            _exiting = false;
        }
    }

    private void ApplyInteraction(SurfaceToolKind kind)
    {
        var hand = !_idle && kind == SurfaceToolKind.Hand;
        var select = !_idle && kind == SurfaceToolKind.Select;
        var text = !_idle && kind == SurfaceToolKind.SelectText;
        var zoom = !_idle && kind == SurfaceToolKind.Zoom;
        _layout.ApplyTools(hand, select, text, zoom);
    }

    private void SubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (_panes.Contains(pane))
        {
            return;
        }

        pane.Attach = AttachShown;
        pane.SelectionChanged += OnSelectionChanged;
        pane.DrawCaptureLost += OnDrawCaptureLost;
        pane.EditorEscape += OnEditorEscape;
        _panes.Add(pane);
    }

    private void UnsubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Attach = null;
        pane.SelectionChanged -= OnSelectionChanged;
        pane.DrawCaptureLost -= OnDrawCaptureLost;
        pane.EditorEscape -= OnEditorEscape;
        _panes.Remove(pane);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (KeepsCommittedStroke(_tools.Kind) || KeepsCommittedBox(_tools.Kind) || KeepsCommittedStamp(_tools.Kind) || KeepsCommittedBand(_tools.Kind))
        {
            _tools.ExitToIdle();
        }
        else if (_idle && SelectedMarkup() is null)
        {
            _tools.ExitToIdle();
        }
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        _tools.ExitToIdle();
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        _keepBox = true;
        try
        {
            _tools.ExitToIdle();
        }
        finally
        {
            _keepBox = false;
        }
    }

    private bool StrokeToolActive()
    {
        return !_idle && (_tools.Kind == SurfaceToolKind.Line
            || _tools.Kind == SurfaceToolKind.Arrow
            || _tools.Kind == SurfaceToolKind.Rectangle
            || _tools.Kind == SurfaceToolKind.Cloud);
    }

    private bool KeepsCommittedStroke(SurfaceToolKind kind)
    {
        if (_idle)
        {
            return false;
        }

        if (kind == SurfaceToolKind.Line)
        {
            return SelectedMarkup() is LineMarkup;
        }

        if (kind == SurfaceToolKind.Arrow)
        {
            return SelectedMarkup() is ArrowMarkup;
        }

        if (kind == SurfaceToolKind.Cloud)
        {
            return SelectedMarkup() is CloudMarkup;
        }

        return kind == SurfaceToolKind.Rectangle && SelectedMarkup() is RectangleMarkup;
    }

    private bool KeepsCommittedMarkup(SurfaceToolKind kind)
    {
        if (KeepsCommittedStroke(kind))
        {
            return true;
        }

        if (!_idle
            && kind == SurfaceToolKind.Typewriter
            && SelectedMarkup() is TypewriterMarkup markup
            && _layout.CurrentPage() is PageSurface page
            && page.Layer.Items.Contains(markup))
        {
            return true;
        }

        if (KeepsCommittedBox(kind))
        {
            return true;
        }

        if (KeepsCommittedStamp(kind))
        {
            return true;
        }

        return _keepBox
            && SelectedMarkup() is IMarkup kept
            && IsBoxedMarkup(kept)
            && _layout.CurrentPage() is PageSurface textPage
            && textPage.Layer.Items.Contains(kept);
    }

    private bool KeepsCommittedBox(SurfaceToolKind kind)
    {
        if (_idle || _layout.CurrentPage() is not PageSurface page || SelectedMarkup() is not IMarkup markup)
        {
            return false;
        }

        if (!page.Layer.Items.Contains(markup))
        {
            return false;
        }

        return (kind == SurfaceToolKind.TextBox && markup is TextBoxMarkup)
            || (kind == SurfaceToolKind.Callout && markup is PdfViewer.Surface.CalloutMarkup);
    }

    private bool KeepsCommittedStamp(SurfaceToolKind kind)
    {
        if (_idle || kind != SurfaceToolKind.Stamp || _layout.CurrentPage() is not PageSurface page)
        {
            return false;
        }

        return SelectedMarkup() is Surface.StampMarkup markup && page.Layer.Items.Contains(markup);
    }

    private bool KeepsCommittedBand(SurfaceToolKind kind)
    {
        if (_idle)
        {
            return false;
        }

        if (kind == SurfaceToolKind.Highlight)
        {
            return SelectedMarkup() is HighlightMarkup;
        }

        return kind == SurfaceToolKind.StrikeThrough && SelectedMarkup() is StrikeThroughMarkup;
    }

    private static bool IsBoxedMarkup(IMarkup? markup)
    {
        return markup is TextBoxMarkup or PdfViewer.Surface.CalloutMarkup;
    }

    private void CommitOpenEditor()
    {
        _layout.CommitOpenEditors();
    }

    private void CancelActiveTool()
    {
        _layout.EachShown(page => page.Cancel());
    }

    private void StopActiveTool()
    {
        _layout.EachShown(page => page.Stop());
    }

    private void ClearSelection()
    {
        _layout.EachShown(page => page.ClearSelection());
    }

    private IMarkup? SelectedMarkup()
    {
        return _layout.CurrentPage()?.Selected;
    }

    private void AttachShown(int page, PageSurface surface)
    {
        if (_idle || _tools.Active is not SurfaceToolDefaults defaults || _layout.SessionOf(surface) is not DocumentSession session)
        {
            surface.Stop();
            return;
        }

        if (UsesBands(defaults.Kind))
        {
            DiscardedTaskFault.Observe(AttachBandAsync(session, page, surface, defaults), _dispatcher, _report);
            return;
        }

        surface.Attach(CreateTool(surface, defaults, []));
    }

    private async Task AttachBandAsync(DocumentSession session, int page, PageSurface surface, SurfaceToolDefaults defaults)
    {
        var fragments = await session.FragmentsAsync(page);
        await _dispatcher.InvokeAsync(() =>
        {
            if (_tools.Active is not SurfaceToolDefaults active || active.Kind != defaults.Kind)
            {
                return;
            }

            surface.Attach(CreateTool(surface, defaults, fragments));
            _layout.SetFragments(session, page, fragments);
        }).Task.ConfigureAwait(true);
    }

    private ISurfaceTool CreateTool(PageSurface surface, SurfaceToolDefaults defaults, IReadOnlyList<PageFragment> fragments)
    {
        var layer = surface.Layer;
        var overlay = surface.Overlay;
        if (defaults.Kind is SurfaceToolKind.Select or SurfaceToolKind.Hand or SurfaceToolKind.SelectText or SurfaceToolKind.Zoom)
        {
            return new SurfacePointerTool();
        }

        if (defaults.Kind == SurfaceToolKind.Stamp)
        {
            return new StampTool(layer, overlay, _stamp());
        }

        if (defaults.Kind == SurfaceToolKind.Line)
        {
            return new LineTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Arrow)
        {
            return new ArrowTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Cloud)
        {
            return new CloudTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            return new TextBoxTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Typewriter)
        {
            return new TypewriterTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Callout)
        {
            return new CalloutTool(layer, overlay, defaults);
        }

        if (defaults.Kind == SurfaceToolKind.Highlight)
        {
            return new HighlightTool(layer, overlay, defaults, fragments);
        }

        if (defaults.Kind == SurfaceToolKind.StrikeThrough)
        {
            return new StrikeThroughTool(layer, overlay, defaults, fragments);
        }

        return new RectangleTool(layer, overlay, defaults);
    }

    private static bool UsesBands(SurfaceToolKind kind)
    {
        return kind is SurfaceToolKind.Highlight or SurfaceToolKind.StrikeThrough;
    }
}
