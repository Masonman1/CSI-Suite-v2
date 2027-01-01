using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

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
    private readonly Button _crop;
    private readonly Button _stampButton;
    private readonly Button _pan;
    private readonly Button _select;
    private readonly Button _selectText;
    private readonly Button _zoom;

    [SuppressMessage("NDepend", "ND1004:AvoidMethodsWithTooManyParameters", Justification = "distinct injected tool-strip buttons.")]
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
        Button crop,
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
        ArgumentNullException.ThrowIfNull(crop);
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
        _crop = crop;
        _stampButton = stampButton;
        _pan = pan;
        _select = select;
        _selectText = selectText;
        _zoom = zoom;
        Mark(_tools.Base, _tools.Kind, _tools.Idle);
    }

    internal void Subscribe()
    {
        _tools.Switched += OnToolChanged;
        _tools.ExitedToIdle += OnToolChanged;
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnToolChanged;
        _tools.ExitedToIdle -= OnToolChanged;
    }

    private void OnToolChanged(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Mark(snapshot.Base, snapshot.Kind, snapshot.Idle);
    }

    private void Mark(SurfaceToolKind basis, SurfaceToolKind kind, bool idle)
    {
        var hand = basis == SurfaceToolKind.Hand;
        var select = basis == SurfaceToolKind.Select;
        var text = basis == SurfaceToolKind.SelectText;
        var zoom = basis == SurfaceToolKind.Zoom;
        MarkButton(_highlight, SurfaceToolKind.Highlight, kind, idle);
        MarkButton(_strikeThrough, SurfaceToolKind.StrikeThrough, kind, idle);
        MarkButton(_textBox, SurfaceToolKind.TextBox, kind, idle);
        MarkButton(_typewriter, SurfaceToolKind.Typewriter, kind, idle);
        MarkButton(_callout, SurfaceToolKind.Callout, kind, idle);
        MarkButton(_rectangle, SurfaceToolKind.Rectangle, kind, idle);
        MarkButton(_line, SurfaceToolKind.Line, kind, idle);
        MarkButton(_arrow, SurfaceToolKind.Arrow, kind, idle);
        MarkButton(_cloud, SurfaceToolKind.Cloud, kind, idle);
        MarkButton(_crop, SurfaceToolKind.Crop, kind, idle);
        MarkButton(_stampButton, SurfaceToolKind.Stamp, kind, idle);
        MarkActive(_pan, hand);
        MarkActive(_select, select);
        MarkActive(_selectText, text);
        MarkActive(_zoom, zoom);
    }

    private void MarkButton(Button button, SurfaceToolKind tool, SurfaceToolKind kind, bool idle)
    {
        button.Background = (Brush)_window.FindResource(!idle && kind == tool ? "App.ActiveTool" : "App.ToolBackground");
    }

    private void MarkActive(Button button, bool active)
    {
        button.Background = (Brush)_window.FindResource(active ? "App.ActiveTool" : "App.ToolBackground");
    }
}
