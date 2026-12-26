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
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnSwitched;
        _tools.ExitedToIdle -= OnExitedToIdle;
        _layout.PaneOpened -= SubscribePane;
        _layout.PaneClosed -= UnsubscribePane;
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

    internal void EnterIdle()
    {
        _idle = true;
    }

    private void OnSwitched(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _idle = false;
    }

    private void OnExitedToIdle(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        EnterIdle();
    }

    private void SubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (_panes.Contains(pane))
        {
            return;
        }

        pane.Attach = AttachShown;
        _panes.Add(pane);
    }

    private void UnsubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Attach = null;
        _panes.Remove(pane);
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
