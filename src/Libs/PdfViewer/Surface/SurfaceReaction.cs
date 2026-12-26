using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.UI;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class SurfaceReaction
{
    private readonly Window _window;
    private readonly ToolSwitch _tools;
    private readonly DocumentPaneLayout _layout;
    private readonly ChromeState _state;
    private readonly SurfacePropertyBar _properties;
    private readonly Func<StampSource?> _stamp;
    private readonly Action<string> _report;
    private readonly TextBoxPropertyBar _textBoxBar;
    private readonly TypewriterPropertyBar _typewriterBar;
    private readonly ShapePropertyBar _shapeBar;
    private readonly RectCloudPropertyBar _rectCloudBar;
    private readonly CalloutPropertyBar _calloutBar;
    private readonly HighlightPropertyBar _highlightBar;
    private readonly StrikePropertyBar _strikeBar;
    private readonly Button _highlight;
    private readonly Button _strikeThrough;
    private readonly Button _textBox;
    private readonly Button _typewriter;
    private readonly Button _callout;
    private readonly Button _rectangle;
    private readonly Button _line;
    private readonly Button _arrow;
    private readonly Button _cloud;
    private readonly Button _stampButton;
    private readonly Button _pan;
    private readonly Button _select;
    private readonly Button _selectText;
    private readonly Button _zoom;
    private readonly List<DocumentPane> _panes = [];
    private bool _idle;
    private bool _exiting;
    private bool _keepBox;

    public SurfaceReaction(
        Window window,
        ToolSwitch tools,
        DocumentPaneLayout layout,
        ChromeState state,
        SurfacePropertyBar properties,
        Func<StampSource?> stamp,
        Action<string> report,
        TextBoxPropertyBar textBoxBar,
        TypewriterPropertyBar typewriterBar,
        ShapePropertyBar shapeBar,
        RectCloudPropertyBar rectCloudBar,
        CalloutPropertyBar calloutBar,
        HighlightPropertyBar highlightBar,
        StrikePropertyBar strikeBar,
        Button highlight,
        Button strikeThrough,
        Button textBox,
        Button typewriter,
        Button callout,
        Button rectangle,
        Button line,
        Button arrow,
        Button cloud,
        Button stampButton,
        Button pan,
        Button select,
        Button selectText,
        Button zoom)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(stamp);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(textBoxBar);
        ArgumentNullException.ThrowIfNull(typewriterBar);
        ArgumentNullException.ThrowIfNull(shapeBar);
        ArgumentNullException.ThrowIfNull(rectCloudBar);
        ArgumentNullException.ThrowIfNull(calloutBar);
        ArgumentNullException.ThrowIfNull(highlightBar);
        ArgumentNullException.ThrowIfNull(strikeBar);
        ArgumentNullException.ThrowIfNull(highlight);
        ArgumentNullException.ThrowIfNull(strikeThrough);
        ArgumentNullException.ThrowIfNull(textBox);
        ArgumentNullException.ThrowIfNull(typewriter);
        ArgumentNullException.ThrowIfNull(callout);
        ArgumentNullException.ThrowIfNull(rectangle);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(arrow);
        ArgumentNullException.ThrowIfNull(cloud);
        ArgumentNullException.ThrowIfNull(stampButton);
        ArgumentNullException.ThrowIfNull(pan);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(selectText);
        ArgumentNullException.ThrowIfNull(zoom);
        _window = window;
        _tools = tools;
        _layout = layout;
        _state = state;
        _properties = properties;
        _stamp = stamp;
        _report = report;
        _textBoxBar = textBoxBar;
        _typewriterBar = typewriterBar;
        _shapeBar = shapeBar;
        _rectCloudBar = rectCloudBar;
        _calloutBar = calloutBar;
        _highlightBar = highlightBar;
        _strikeBar = strikeBar;
        _highlight = highlight;
        _strikeThrough = strikeThrough;
        _textBox = textBox;
        _typewriter = typewriter;
        _callout = callout;
        _rectangle = rectangle;
        _line = line;
        _arrow = arrow;
        _cloud = cloud;
        _stampButton = stampButton;
        _pan = pan;
        _select = select;
        _selectText = selectText;
        _zoom = zoom;
    }

    internal void Subscribe()
    {
        _tools.Switched += ApplySwitchedTool;
        _tools.ExitedToIdle += ExitToIdleFromSwitch;
        _layout.PaneOpened += SubscribePane;
        _layout.PaneClosed += UnsubscribePane;
        _state.Subscribe();
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= ApplySwitchedTool;
        _tools.ExitedToIdle -= ExitToIdleFromSwitch;
        _layout.PaneOpened -= SubscribePane;
        _layout.PaneClosed -= UnsubscribePane;
        _state.Unsubscribe();
        foreach (var pane in _panes.ToArray())
        {
            UnsubscribePane(pane);
        }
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

    private void ApplySwitchedTool(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _idle = false;
        ApplyInteraction(snapshot.Kind);
        AttachTool();
        ShowPropertyBar(snapshot.Active);
        _report(string.Empty);
    }

    private void ExitToIdleFromSwitch(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ExitToIdle(snapshot.Kind);
    }

    internal void ExitToIdle()
    {
        ExitToIdle(_tools.Kind);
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
            ShowPropertyBar(_tools.Active);
        }
        finally
        {
            _exiting = false;
        }
    }

    internal void ApplyInteraction()
    {
        ApplyInteraction(_tools.Kind);
    }

    private void ApplyInteraction(SurfaceToolKind kind)
    {
        var hand = !_idle && kind == SurfaceToolKind.Hand;
        var select = !_idle && kind == SurfaceToolKind.Select;
        var text = !_idle && kind == SurfaceToolKind.SelectText;
        var zoom = !_idle && kind == SurfaceToolKind.Zoom;
        _layout.ApplyTools(hand, select, text, zoom);
        Mark(_highlight, SurfaceToolKind.Highlight, kind);
        Mark(_strikeThrough, SurfaceToolKind.StrikeThrough, kind);
        Mark(_textBox, SurfaceToolKind.TextBox, kind);
        Mark(_typewriter, SurfaceToolKind.Typewriter, kind);
        Mark(_callout, SurfaceToolKind.Callout, kind);
        Mark(_rectangle, SurfaceToolKind.Rectangle, kind);
        Mark(_line, SurfaceToolKind.Line, kind);
        Mark(_arrow, SurfaceToolKind.Arrow, kind);
        Mark(_cloud, SurfaceToolKind.Cloud, kind);
        Mark(_stampButton, SurfaceToolKind.Stamp, kind);
        MarkActive(_pan, hand);
        MarkActive(_select, select);
        MarkActive(_selectText, text);
        MarkActive(_zoom, zoom);
    }

    internal void AttachTool()
    {
        _layout.AttachShown();
    }

    internal void ShowPropertyBar()
    {
        ShowPropertyBar(_tools.Active);
    }

    private void ShowPropertyBar(SurfaceToolDefaults? active)
    {
        _textBoxBar.Visibility = Visibility.Collapsed;
        _typewriterBar.Visibility = Visibility.Collapsed;
        _shapeBar.Visibility = Visibility.Collapsed;
        _rectCloudBar.Visibility = Visibility.Collapsed;
        _calloutBar.Visibility = Visibility.Collapsed;
        _highlightBar.Visibility = Visibility.Collapsed;
        _strikeBar.Visibility = Visibility.Collapsed;
        if (_properties.Show(active) is UserControl bar)
        {
            bar.Visibility = Visibility.Visible;
        }
    }

    internal bool CancelPendingStroke()
    {
        if (!StrokeToolActive())
        {
            return false;
        }

        return _layout.CurrentPage() is PageSurface page && page.Cancel();
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (KeepsCommittedStroke(_tools.Kind) || KeepsCommittedBox(_tools.Kind) || KeepsCommittedStamp(_tools.Kind) || KeepsCommittedBand(_tools.Kind))
        {
            ExitToIdle();
        }
        else if (_idle && SelectedMarkup() is null)
        {
            ExitToIdle();
        }

        ShowPropertyBar();
    }

    private void OnDrawCaptureLost(object? sender, EventArgs e)
    {
        ExitToIdle();
    }

    private void OnEditorEscape(object? sender, EventArgs e)
    {
        _keepBox = true;
        try
        {
            ExitToIdle();
        }
        finally
        {
            _keepBox = false;
        }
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
            DiscardedTaskFault.Observe(AttachBandAsync(session, page, surface, defaults), _window.Dispatcher, _report);
            return;
        }

        surface.Attach(CreateTool(surface, defaults, []));
    }

    private async Task AttachBandAsync(DocumentSession session, int page, PageSurface surface, SurfaceToolDefaults defaults)
    {
        var fragments = await session.FragmentsAsync(page);
        await _window.Dispatcher.InvokeAsync(() =>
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

    private void Mark(Button button, SurfaceToolKind tool, SurfaceToolKind kind)
    {
        button.Background = (Brush)_window.FindResource(!_idle && kind == tool ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)_window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }
}
