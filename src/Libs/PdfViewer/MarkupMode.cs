using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupMode
{
    public const double DefaultThickness = 1;
    public const double DefaultOpacity = PdfMarkup.MaximumOpacity;

    private readonly MarkupSession _session = new();
    private readonly TextMarkupSession _textSession = new();
    private readonly StampMarkupSession _stampSession = new();
    private readonly MarkupStore _store = new();
    private readonly MarkupSelection _selection = new();
    private bool _active;
    private bool _dragging;
    private bool _selecting;
    private Point _pressPoint;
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
    private double _opacity = DefaultOpacity;
    private double _fontSize = TextMarkup.DefaultFontSize;

    public bool IsActive => _active;

    public MarkupToolKind Tool
    {
        get
        {
            if (!_active)
            {
                return MarkupToolKind.None;
            }

            if (_textTool)
            {
                return _textKind == TextMarkupKind.TextBox
                    ? MarkupToolKind.TextBox
                    : MarkupToolKind.Typewriter;
            }

            if (_stampTool)
            {
                if (_stampImage is not null)
                {
                    return MarkupToolKind.Image;
                }

                return _stampKind switch
                {
                    StampKind.Approved => MarkupToolKind.Approved,
                    StampKind.Draft => MarkupToolKind.Draft,
                    StampKind.Confidential => MarkupToolKind.Confidential,
                    StampKind.Final => MarkupToolKind.Final,
                    _ => MarkupToolKind.Image,
                };
            }

            return _kind == MarkupKind.Line ? MarkupToolKind.Line : MarkupToolKind.Rectangle;
        }
    }

    public IReadOnlyList<PdfMarkup> Selected => _selection.Items;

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

    public double Opacity
    {
        get => _opacity;
        set
        {
            if (!PdfMarkup.IsOpacity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _opacity = value;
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
        _selection.Clear();
        _active = true;
        _textTool = false;
        _stampTool = false;
        _kind = kind;
    }

    public void BeginText(TextMarkupKind kind)
    {
        CancelDraft();
        Abandon();
        _selection.Clear();
        _active = true;
        _textTool = true;
        _stampTool = false;
        _textKind = kind;
    }

    public void BeginStamp(StampKind kind)
    {
        CancelDraft();
        Abandon();
        _selection.Clear();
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
        _selection.Clear();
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
        _selection.Clear();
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

    public void Press(Point pagePoint, Size pageSize, int page)
    {
        if (!_active)
        {
            return;
        }

        _pressPoint = pagePoint;
        _selecting = false;
        if (_textTool)
        {
            _textSession.Press(pagePoint, pageSize);
        }
        else if (_stampTool)
        {
            _stampSession.Press(pagePoint, pageSize);
        }
        else if (page >= 1 && MarkupSelection.Hit(pagePoint, _store.ForPage(page)) is not null)
        {
            _selecting = true;
        }
        else
        {
            _selection.Clear();
            _session.Press(pagePoint, pageSize);
        }

        _dragging = true;
    }

    public bool Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging || _selecting)
        {
            return _dragging;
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

    public bool Release(int page, bool extend)
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        if (_selecting)
        {
            _selecting = false;
            _selection.Click(_pressPoint, page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>(), extend);
            return true;
        }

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

        var markup = _session.Release(_kind, page, _color, _thickness, _opacity);
        if (markup is not null)
        {
            _store.Add(markup);
            _selection.Clear();
            return true;
        }

        _selection.Click(_pressPoint, page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>(), extend);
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
        _selecting = false;
        _session.Cancel();
        _textSession.Cancel();
        _stampSession.Cancel();
        return true;
    }

    public void ClearSelection()
    {
        _selection.Clear();
    }

    public void SelectAt(Point pagePoint, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        _selection.Click(pagePoint, _store.ForPage(page), extend);
    }

    public void SelectIn(Rect pageRect, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        _selection.Rectangle(pageRect, _store.ForPage(page), extend);
    }

    public bool DeleteSelected()
    {
        var selected = _selection.Take();
        if (selected.Count == 0)
        {
            return false;
        }

        foreach (var markup in selected)
        {
            _store.Remove(markup);
        }

        return true;
    }

    public void ApplyColor(Color color)
    {
        if (_selection.Items.Count == 0)
        {
            Color = color;
            return;
        }

        Edit((markup) => markup.With(color, markup.Thickness, markup.Opacity));
    }

    public void ApplyThickness(double thickness)
    {
        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (_selection.Items.Count == 0)
        {
            Thickness = thickness;
            return;
        }

        Edit((markup) => markup.With(markup.Color, thickness, markup.Opacity));
    }

    public void ApplyOpacity(double opacity)
    {
        if (!PdfMarkup.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (_selection.Items.Count == 0)
        {
            Opacity = opacity;
            return;
        }

        Edit((markup) => markup.With(markup.Color, markup.Thickness, opacity));
    }

    public void SetDefaults(MarkupDefaultValues values)
    {
        Color = values.Color;
        Thickness = values.Thickness;
        Opacity = values.Opacity;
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
        if (page >= 1 && _dragging && !_selecting)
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
                draft = _session.Draft(_kind, page, _color, _thickness, _opacity);
            }
        }

        overlay.Show(strokes, text, stamps, draft, textDraft, stampDraft, _selection.Items.ToArray(), zoom);
    }

    private void Edit(Func<PdfMarkup, PdfMarkup> update)
    {
        foreach (var markup in _selection.Items.ToArray())
        {
            var updated = update(markup);
            _store.Replace(markup, updated);
            _selection.Replace(markup, updated);
        }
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
