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
    private readonly Action<int, PageSurface, IReadOnlyList<System.Windows.Point>> _cropped;
    private readonly List<DocumentPane> _panes = [];

    public ToolAttacher(
        Dispatcher dispatcher,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        Func<StampSource?> stamp,
        Action<string> report,
        Action<int, PageSurface, IReadOnlyList<System.Windows.Point>> cropped)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(stamp);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(cropped);
        _dispatcher = dispatcher;
        _tools = tools;
        _layout = layout;
        _stamp = stamp;
        _report = report;
        _cropped = cropped;
    }

    internal void Subscribe()
    {
        _tools.Switched += OnSwitched;
        _layout.PaneOpened += SubscribePane;
        _layout.PaneClosed += UnsubscribePane;
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnSwitched;
        _layout.PaneOpened -= SubscribePane;
        _layout.PaneClosed -= UnsubscribePane;
        foreach (var pane in _panes.ToArray())
        {
            UnsubscribePane(pane);
        }
    }

    internal void AttachTool()
    {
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
        AttachTool();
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
        if (_tools.KeepsCommittedStroke(_tools.Kind) || _tools.KeepsCommittedBox(_tools.Kind) || _tools.KeepsCommittedStamp(_tools.Kind) || _tools.KeepsCommittedBand(_tools.Kind))
        {
            _tools.ExitToIdle();
        }
        else if (_tools.Idle && _tools.SelectedMarkup() is null)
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
        _tools.KeepBox(true);
        try
        {
            _tools.ExitToIdle();
        }
        finally
        {
            _tools.KeepBox(false);
        }
    }

    private bool StrokeToolActive()
    {
        return !_tools.Idle && (_tools.Kind == SurfaceToolKind.Line
            || _tools.Kind == SurfaceToolKind.Arrow
            || _tools.Kind == SurfaceToolKind.Rectangle
            || _tools.Kind == SurfaceToolKind.Cloud
            || _tools.Kind == SurfaceToolKind.Crop);
    }

    private void AttachShown(int page, PageSurface surface)
    {
        if (_tools.Active is not SurfaceToolDefaults defaults || _layout.SessionOf(surface) is not DocumentSession session)
        {
            surface.Stop();
            return;
        }

        if (UsesBands(defaults.Kind))
        {
            DiscardedTaskFault.Observe(AttachBandAsync(session, page, surface, defaults), _dispatcher, _report);
            return;
        }

        surface.Attach(CreateTool(page, surface, defaults, []));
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

            surface.Attach(CreateTool(page, surface, defaults, fragments));
            _layout.SetFragments(session, page, fragments);
        }).Task.ConfigureAwait(true);
    }

    private ISurfaceTool CreateTool(int page, PageSurface surface, SurfaceToolDefaults defaults, IReadOnlyList<PageFragment> fragments)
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

        if (defaults.Kind == SurfaceToolKind.Crop)
        {
            return new CropTool(overlay, vertices => _cropped(page, surface, vertices));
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
            return new HighlightTool(layer, surface.BandPreview, defaults, fragments);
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
