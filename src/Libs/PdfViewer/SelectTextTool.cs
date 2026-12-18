using System.Text;
using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class SelectTextTool : PointerTool
{
    private readonly PanePair<TextHighlightOverlay> _overlays;
    private readonly DragCapture _drag = new();
    private readonly Func<bool> _controlDown;
    private readonly Func<bool> _editorOpen;
    private readonly Func<int, IReadOnlyList<PageFragment>> _readFragments;
    private readonly List<PageFragment> _fragments = [];

    private string _selectedText = string.Empty;
    private Point _textOrigin;

    public SelectTextTool(
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<bool> controlDown,
        Func<bool> editorOpen,
        Func<int, IReadOnlyList<PageFragment>> readFragments)
        : base(scroll, isActive, wheelZoom)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(controlDown);
        ArgumentNullException.ThrowIfNull(editorOpen);
        ArgumentNullException.ThrowIfNull(readFragments);
        _overlays = new PanePair<TextHighlightOverlay>(secondary, new TextHighlightOverlay(), new TextHighlightOverlay());
        _controlDown = controlDown;
        _editorOpen = editorOpen;
        _readFragments = readFragments;
    }

    public TextHighlightOverlay PrimaryOverlay => _overlays.Primary;

    public TextHighlightOverlay SecondaryOverlay => _overlays.Secondary;

    public int HighlightCount => PrimaryOverlay.HighlightCount;

    public override void OnDeactivated()
    {
        ClearTextHighlight();
    }

    public override void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!_drag.IsOn(pane))
        {
            return;
        }

        SelectText(pane, e.GetPosition(pane.PageImage));
        e.Handled = true;
    }

    public override void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (_drag.End(pane))
        {
            e.Handled = true;
        }
    }

    public override void OnLostCapture(PagePane pane)
    {
        _drag.End(pane);
    }

    public override bool TryCopy(KeyEventArgs e)
    {
        if (e.Key != Key.C || _editorOpen() || _selectedText.Length == 0 || !_controlDown())
        {
            return false;
        }

        Clipboard.SetText(_selectedText);
        return true;
    }

    public void SetZoom(PagePane pane, double zoom)
    {
        _overlays.For(pane).SetZoom(zoom);
    }

    public void OnPageChanged(PagePane pane)
    {
        if (ReferenceEquals(pane, _drag.Pane))
        {
            ClearTextHighlight();
        }
    }

    protected override Cursor? ChooseCursor(PagePane pane)
    {
        return ToolCursor.Text;
    }

    protected override void Down(PagePane pane, MouseButtonEventArgs e)
    {
        BeginTextSelection(pane, e.GetPosition(pane.PageImage));
        e.Handled = true;
    }

    private void BeginTextSelection(PagePane pane, Point origin)
    {
        ClearTextHighlight();
        _textOrigin = origin;
        _fragments.AddRange(_readFragments(pane.Page));
        SelectText(pane, origin);
        _drag.Begin(pane);
    }

    private void SelectText(PagePane pane, Point point)
    {
        var drag = new Rect(_textOrigin, point);
        var hits = new List<Rect>();
        var text = new StringBuilder();
        foreach (var fragment in _fragments)
        {
            if (!fragment.Bounds.IntersectsWith(drag))
            {
                continue;
            }

            hits.Add(fragment.Bounds);
            text.Append(fragment.Text);
        }

        _selectedText = text.ToString();
        _overlays.For(pane).Show(HighlightSnap.Bands(hits), pane.Zoom);
    }

    private void ClearTextHighlight()
    {
        _selectedText = string.Empty;
        _fragments.Clear();
        PrimaryOverlay.Clear();
        SecondaryOverlay.Clear();
        _drag.Cancel();
    }
}
