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
    private readonly Func<byte[]> _copyDocument;
    private readonly Func<int> _pageCount;
    private readonly List<PageText.PageChar> _chars = [];

    private string _selectedText = string.Empty;
    private Point _textOrigin;

    public SelectTextTool(
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<PagePane, MouseEventArgs, bool> toolHandles,
        Func<bool> controlDown,
        Func<bool> editorOpen,
        Func<byte[]> copyDocument,
        Func<int> pageCount)
        : base(scroll, isActive, wheelZoom, toolHandles)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(controlDown);
        ArgumentNullException.ThrowIfNull(editorOpen);
        ArgumentNullException.ThrowIfNull(copyDocument);
        ArgumentNullException.ThrowIfNull(pageCount);
        _overlays = new PanePair<TextHighlightOverlay>(secondary, new TextHighlightOverlay(), new TextHighlightOverlay());
        _controlDown = controlDown;
        _editorOpen = editorOpen;
        _copyDocument = copyDocument;
        _pageCount = pageCount;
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

        PageText.Copy(_selectedText);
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
        return Cursors.IBeam;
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
        _chars.AddRange(PageText.Chars(_copyDocument(), pane.Page, _pageCount()));
        SelectText(pane, origin);
        _drag.Begin(pane);
    }

    private void SelectText(PagePane pane, Point point)
    {
        var drag = new Rect(_textOrigin, point);
        var hits = new List<Rect>();
        var text = new StringBuilder();
        foreach (var character in _chars)
        {
            if (!character.Bounds.IntersectsWith(drag))
            {
                continue;
            }

            hits.Add(character.Bounds);
            text.Append(character.Value);
        }

        _selectedText = text.ToString();
        _overlays.For(pane).Show(hits, pane.Zoom);
    }

    private void ClearTextHighlight()
    {
        _selectedText = string.Empty;
        _chars.Clear();
        PrimaryOverlay.Clear();
        SecondaryOverlay.Clear();
        _drag.Cancel();
    }
}
