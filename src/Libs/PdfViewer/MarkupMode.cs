using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupMode
{
    public const double DefaultThickness = 1;

    private readonly MarkupSession _session = new();
    private readonly TextMarkupSession _textSession = new();
    private readonly StampMarkupSession _stampSession = new();
    private readonly MarkupStore _store = new();
    private bool _active;
    private bool _dragging;
    private bool _textTool;
    private bool _stampTool;
    private MarkupKind _kind = MarkupKind.Line;
    private TextMarkupKind _textKind = TextMarkupKind.Typewriter;
    private StampKind? _stampKind;
    private BitmapSource? _stampImage;
    private TextMarkup? _pending;
    private TextMarkup? _editing;
    private int _epoch;
    private Color _color = Colors.Black;
    private double _thickness = DefaultThickness;
    private double _fontSize = TextMarkup.DefaultFontSize;

    public bool IsActive => _active;

    public int Epoch => _epoch;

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

    public double FontSize
    {
        get => _fontSize;
        set
        {
            if (!TextMarkup.IsFontSize(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _fontSize = value;
        }
    }

    public void Begin(MarkupKind kind)
    {
        CancelDraft();
        Abandon();
        _active = true;
        _textTool = false;
        _stampTool = false;
        _kind = kind;
    }

    public void BeginText(TextMarkupKind kind)
    {
        CancelDraft();
        Abandon();
        _active = true;
        _textTool = true;
        _stampTool = false;
        _textKind = kind;
    }

    public void BeginStamp(StampKind kind)
    {
        CancelDraft();
        Abandon();
        _active = true;
        _textTool = false;
        _stampTool = true;
        _stampKind = kind;
        _stampImage = null;
    }

    public void BeginImageStamp(BitmapSource image)
    {
        var frozen = StampMarkup.Freeze(image);
        CancelDraft();
        Abandon();
        _active = true;
        _textTool = false;
        _stampTool = true;
        _stampKind = null;
        _stampImage = frozen;
    }

    public bool Cancel()
    {
        var ended = CancelDraft();
        Abandon();
        _active = false;
        return ended;
    }

    public bool Clear()
    {
        var ended = CancelDraft();
        Abandon();
        _active = false;
        _store.Clear();
        return ended;
    }

    public IReadOnlyList<PdfMarkup> On(int page)
    {
        return _store.ForPage(page);
    }

    public IReadOnlyList<TextMarkup> TextOn(int page)
    {
        return _store.TextForPage(page);
    }

    public IReadOnlyList<StampMarkup> StampsOn(int page)
    {
        return _store.StampsForPage(page);
    }

    public bool TryEdit(Point pagePoint, int page, out TextMarkup markup)
    {
        markup = null!;
        if (!_textTool || page < 1)
        {
            return false;
        }

        var markups = _store.TextForPage(page);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            if (!TextMarkupLayout.Hits(markups[index], pagePoint))
            {
                continue;
            }

            markup = markups[index];
            _editing = markup;
            _pending = null;
            return true;
        }

        return false;
    }

    public void Press(Point pagePoint, Size pageSize)
    {
        if (!_active)
        {
            return;
        }

        if (_textTool)
        {
            _textSession.Press(pagePoint, pageSize);
        }
        else if (_stampTool)
        {
            _stampSession.Press(pagePoint, pageSize);
        }
        else
        {
            _session.Press(pagePoint, pageSize);
        }

        _dragging = true;
    }

    public bool Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging)
        {
            return false;
        }

        if (_textTool)
        {
            _textSession.Move(pagePoint, pageSize);
        }
        else if (_stampTool)
        {
            _stampSession.Move(pagePoint, pageSize);
        }
        else
        {
            _session.Move(pagePoint, pageSize);
        }

        return true;
    }

    public bool Release(int page)
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        if (_textTool)
        {
            _pending = _textSession.Release(_textKind, page, _color, _fontSize);
            return true;
        }

        if (_stampTool)
        {
            var stamp = CaptureStamp(page, commit: true);
            if (stamp is not null)
            {
                _store.Add(stamp);
            }

            return true;
        }

        var markup = _session.Release(_kind, page, _color, _thickness);
        if (markup is not null)
        {
            _store.Add(markup);
        }

        return true;
    }

    public TextMarkup? TakePlacement()
    {
        return _pending;
    }

    public void Commit(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            Abandon();
            return;
        }

        if (_editing is TextMarkup existing)
        {
            _store.Replace(existing, existing.With(text, _fontSize, _color));
            _editing = null;
            return;
        }

        if (_pending is TextMarkup placement)
        {
            _store.Add(new TextMarkup(placement.Kind, placement.Page, placement.Start, placement.End, text, _fontSize, _color));
            _pending = null;
        }
    }

    public void Abandon()
    {
        _pending = null;
        _editing = null;
        _epoch++;
    }

    public bool CancelDraft()
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        _session.Cancel();
        _textSession.Cancel();
        _stampSession.Cancel();
        return true;
    }

    public void Apply(MarkupOverlay overlay, int page, double zoom)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        var strokes = page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>();
        var text = page >= 1 ? VisibleText(page) : Array.Empty<TextMarkup>();
        var stamps = page >= 1 ? _store.StampsForPage(page) : Array.Empty<StampMarkup>();
        PdfMarkup? draft = null;
        TextMarkup? textDraft = null;
        StampMarkup? stampDraft = null;
        if (page >= 1 && _dragging)
        {
            if (_textTool)
            {
                textDraft = _textSession.Draft(_textKind, page, _color, _fontSize);
            }
            else if (_stampTool)
            {
                stampDraft = CaptureStamp(page, commit: false);
            }
            else
            {
                draft = _session.Draft(_kind, page, _color, _thickness);
            }
        }

        overlay.Show(strokes, text, stamps, draft, textDraft, stampDraft, zoom);
    }

    private StampMarkup? CaptureStamp(int page, bool commit)
    {
        if (_stampImage is BitmapSource image)
        {
            return commit ? _stampSession.Release(image, page) : _stampSession.Draft(image, page);
        }

        if (_stampKind is not StampKind kind)
        {
            throw new InvalidOperationException("Stamp tool has no stamp.");
        }

        return commit ? _stampSession.Release(kind, page) : _stampSession.Draft(kind, page);
    }

    private IReadOnlyList<TextMarkup> VisibleText(int page)
    {
        var text = _store.TextForPage(page);
        if (_editing is null)
        {
            return text;
        }

        var visible = new List<TextMarkup>(text.Count);
        foreach (var markup in text)
        {
            if (!ReferenceEquals(markup, _editing))
            {
                visible.Add(markup);
            }
        }

        return visible;
    }
}
