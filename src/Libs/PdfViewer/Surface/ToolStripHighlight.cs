using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class ToolStripHighlight
{
    private readonly Window _window;
    private readonly ToolSwitch _tools;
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
    private bool _idle = true;

    public ToolStripHighlight(
        Window window,
        ToolSwitch tools,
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
        Mark(_tools.Kind);
    }

    internal void Subscribe()
    {
        _tools.Switched += OnSwitched;
        _tools.ExitedToIdle += OnExitedToIdle;
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnSwitched;
        _tools.ExitedToIdle -= OnExitedToIdle;
    }

    private void OnSwitched(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _idle = false;
        Mark(snapshot.Kind);
    }

    private void OnExitedToIdle(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _idle = true;
        Mark(snapshot.Kind);
    }

    private void Mark(SurfaceToolKind kind)
    {
        var hand = !_idle && kind == SurfaceToolKind.Hand;
        var select = !_idle && kind == SurfaceToolKind.Select;
        var text = !_idle && kind == SurfaceToolKind.SelectText;
        var zoom = !_idle && kind == SurfaceToolKind.Zoom;
        MarkButton(_highlight, SurfaceToolKind.Highlight, kind);
        MarkButton(_strikeThrough, SurfaceToolKind.StrikeThrough, kind);
        MarkButton(_textBox, SurfaceToolKind.TextBox, kind);
        MarkButton(_typewriter, SurfaceToolKind.Typewriter, kind);
        MarkButton(_callout, SurfaceToolKind.Callout, kind);
        MarkButton(_rectangle, SurfaceToolKind.Rectangle, kind);
        MarkButton(_line, SurfaceToolKind.Line, kind);
        MarkButton(_arrow, SurfaceToolKind.Arrow, kind);
        MarkButton(_cloud, SurfaceToolKind.Cloud, kind);
        MarkButton(_stampButton, SurfaceToolKind.Stamp, kind);
        MarkActive(_pan, hand);
        MarkActive(_select, select);
        MarkActive(_selectText, text);
        MarkActive(_zoom, zoom);
    }

    private void MarkButton(Button button, SurfaceToolKind tool, SurfaceToolKind kind)
    {
        button.Background = (Brush)_window.FindResource(!_idle && kind == tool ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)_window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }
}
