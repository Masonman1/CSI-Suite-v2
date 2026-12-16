using System.Text;
using System.Windows;
using System.Windows.Input;
using PDFiumCore;

namespace PdfViewer;

internal sealed class SelectTextTool : IPointerTool
{
    private readonly PagePane _secondary;
    private readonly ContinuousScrollTool _scroll;
    private readonly Func<PagePane, bool> _isActive;
    private readonly Action<PagePane, MouseWheelEventArgs> _wheelZoom;
    private readonly Func<bool> _controlDown;
    private readonly Func<bool> _editorOpen;
    private readonly Func<byte[]> _copyDocument;
    private readonly Func<int> _pageCount;
    private readonly List<PageChar> _chars = [];

    private bool _textDrag;
    private string _selectedText = string.Empty;
    private PagePane? _textPane;
    private Point _textOrigin;

    public SelectTextTool(
        PagePane secondary,
        ContinuousScrollTool scroll,
        Func<PagePane, bool> isActive,
        Action<PagePane, MouseWheelEventArgs> wheelZoom,
        Func<bool> controlDown,
        Func<bool> editorOpen,
        Func<byte[]> copyDocument,
        Func<int> pageCount)
    {
        ArgumentNullException.ThrowIfNull(secondary);
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(isActive);
        ArgumentNullException.ThrowIfNull(wheelZoom);
        ArgumentNullException.ThrowIfNull(controlDown);
        ArgumentNullException.ThrowIfNull(editorOpen);
        ArgumentNullException.ThrowIfNull(copyDocument);
        ArgumentNullException.ThrowIfNull(pageCount);
        _secondary = secondary;
        _scroll = scroll;
        _isActive = isActive;
        _wheelZoom = wheelZoom;
        _controlDown = controlDown;
        _editorOpen = editorOpen;
        _copyDocument = copyDocument;
        _pageCount = pageCount;
        PrimaryOverlay = new TextHighlightOverlay();
        SecondaryOverlay = new TextHighlightOverlay();
    }

    public TextHighlightOverlay PrimaryOverlay { get; }

    public TextHighlightOverlay SecondaryOverlay { get; }

    public int HighlightCount => PrimaryOverlay.HighlightCount;

    public Cursor? CursorFor(PagePane pane)
    {
        return _scroll.Resolve(pane, _isActive(pane), Cursors.IBeam);
    }

    public void OnActivated()
    {
    }

    public void OnDeactivated()
    {
        ClearTextHighlight();
    }

    public void OnPointerDown(PagePane pane, MouseButtonEventArgs e)
    {
        BeginTextSelection(pane, e.GetPosition(pane.PageImage));
        e.Handled = true;
    }

    public void OnPointerMove(PagePane pane, MouseEventArgs e)
    {
        if (!_textDrag || !ReferenceEquals(pane, _textPane))
        {
            return;
        }

        SelectText(pane, e.GetPosition(pane.PageImage));
        e.Handled = true;
    }

    public void OnPointerUp(PagePane pane, MouseButtonEventArgs e)
    {
        if (EndTextDrag(pane))
        {
            e.Handled = true;
        }
    }

    public void OnLostCapture(PagePane pane)
    {
        EndTextDrag(pane);
    }

    public void OnWheel(PagePane pane, MouseWheelEventArgs e)
    {
        _scroll.OnWheel(pane, e, _wheelZoom);
    }

    public bool TryCopy(KeyEventArgs e)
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
        Overlay(pane).SetZoom(zoom);
    }

    public void OnPageChanged(PagePane pane)
    {
        if (ReferenceEquals(pane, _textPane))
        {
            ClearTextHighlight();
        }
    }

    private void BeginTextSelection(PagePane pane, Point origin)
    {
        ClearTextHighlight();
        _textPane = pane;
        _textOrigin = origin;
        _textDrag = true;
        _chars.AddRange(LoadChars(pane.Page));
        SelectText(pane, origin);
        pane.Viewport.CaptureMouse();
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
        Overlay(pane).Show(hits, pane.Zoom);
    }

    private bool EndTextDrag(PagePane pane)
    {
        if (!_textDrag || !ReferenceEquals(pane, _textPane))
        {
            return false;
        }

        _textDrag = false;
        pane.ReleaseCapture();
        return true;
    }

    private void ClearTextHighlight()
    {
        var pane = _textPane;
        var release = _textDrag;
        _textDrag = false;
        _textPane = null;
        _selectedText = string.Empty;
        _chars.Clear();
        PrimaryOverlay.Clear();
        SecondaryOverlay.Clear();
        if (release)
        {
            pane?.ReleaseCapture();
        }
    }

    private TextHighlightOverlay Overlay(PagePane pane)
    {
        return ReferenceEquals(pane, _secondary) ? SecondaryOverlay : PrimaryOverlay;
    }

    private List<PageChar> LoadChars(int page)
    {
        var chars = new List<PageChar>();
        if (page < 1 || _pageCount() < 1)
        {
            return chars;
        }

        using var document = PdfMemDocument.Open(_copyDocument());
        var pdfPage = fpdfview.FPDF_LoadPage(document.Handle, page - 1);
        if (pdfPage is null)
        {
            return chars;
        }

        try
        {
            var height = fpdfview.FPDF_GetPageHeightF(pdfPage);
            var textPage = fpdf_text.FPDFTextLoadPage(pdfPage);
            if (textPage is null)
            {
                return chars;
            }

            try
            {
                var count = fpdf_text.FPDFTextCountChars(textPage);
                for (var index = 0; index < count; index++)
                {
                    double left = 0;
                    double right = 0;
                    double bottom = 0;
                    double top = 0;
                    if (fpdf_text.FPDFTextGetCharBox(textPage, index, ref left, ref right, ref bottom, ref top) == 0)
                    {
                        continue;
                    }

                    var unicode = fpdf_text.FPDFTextGetUnicode(textPage, index);
                    if (unicode == 0 || unicode > char.MaxValue)
                    {
                        continue;
                    }

                    var bounds = ToPageDip(left, right, bottom, top, height);
                    if (bounds.IsEmpty)
                    {
                        continue;
                    }

                    chars.Add(new PageChar(bounds, (char)unicode));
                }
            }
            finally
            {
                fpdf_text.FPDFTextClosePage(textPage);
            }
        }
        finally
        {
            fpdfview.FPDF_ClosePage(pdfPage);
        }

        return chars;
    }

    private static Rect ToPageDip(double left, double right, double bottom, double top, float pageHeight)
    {
        var x = PdfUnits.ToDips(Math.Min(left, right));
        var y = PdfUnits.ToDips(pageHeight - Math.Max(bottom, top));
        var width = PdfUnits.ToDips(Math.Abs(right - left));
        var height = PdfUnits.ToDips(Math.Abs(top - bottom));
        return new Rect(x, y, width, height);
    }

    private readonly record struct PageChar(Rect Bounds, char Value);
}
