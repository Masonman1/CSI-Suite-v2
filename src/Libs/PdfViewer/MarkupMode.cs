using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupMode
{
    public const double DefaultThickness = 1;

    private readonly MarkupSession _session = new();
    private readonly MarkupStore _store = new();
    private bool _active;
    private bool _dragging;
    private MarkupKind _kind = MarkupKind.Line;
    private Color _color = Colors.Black;
    private double _thickness = DefaultThickness;

    public bool IsActive => _active;

    public Color Color
    {
        get => _color;
        set => _color = value;
    }

    public double Thickness
    {
        get => _thickness;
        set
        {
            if (!PdfMarkup.IsThickness(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _thickness = value;
        }
    }

    public void Begin(MarkupKind kind)
    {
        CancelDraft();
        _active = true;
        _kind = kind;
    }

    public bool Cancel()
    {
        var ended = CancelDraft();
        _active = false;
        return ended;
    }

    public bool Clear()
    {
        var ended = CancelDraft();
        _active = false;
        _store.Clear();
        return ended;
    }

    public IReadOnlyList<PdfMarkup> On(int page)
    {
        return _store.ForPage(page);
    }

    public void Press(Point pagePoint, Size pageSize)
    {
        if (!_active)
        {
            return;
        }

        _session.Press(pagePoint, pageSize);
        _dragging = true;
    }

    public bool Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return false;
        }

        _session.Move(pagePoint, pageSize);
        return true;
    }

    public bool Release(int page)
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        var markup = _session.Release(_kind, page, _color, _thickness);
        if (markup is not null)
        {
            _store.Add(markup);
        }

        return true;
    }

    public bool CancelDraft()
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        _session.Cancel();
        return true;
    }

    public void Apply(MarkupOverlay overlay, int page, double zoom)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        var markups = page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>();
        PdfMarkup? draft = null;
        if (page >= 1 && _dragging)
        {
            draft = _session.Draft(_kind, page, _color, _thickness);
        }

        overlay.Show(markups, draft, zoom);
    }
}
