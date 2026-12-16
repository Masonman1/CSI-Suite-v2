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
    private enum StrokeGesture
    {
        None,
        PendingMove,
        Move,
        PendingResize,
        Resize
    }

    private readonly List<PdfMarkup> _gestureOriginal = new();
    private readonly List<PdfMarkup> _gestureCurrent = new();
    private bool _active;
    private bool _dragging;
    private bool _selecting;
    private StrokeGesture _gesture;
    private MarkupHandle _handle;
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
    private ArrowEnds _ends = ArrowEnds.End;
    private ArrowHead _head = ArrowHead.Filled;
    private double _headSize = ArrowEnd.DefaultSize;
    private double _fontSize = TextMarkup.DefaultFontSize;
    private bool _claimKeyboard;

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

            return _kind switch
            {
                MarkupKind.Line => MarkupToolKind.Line,
                MarkupKind.Arrow => MarkupToolKind.Arrow,
                _ => MarkupToolKind.Rectangle,
            };
        }
    }

    internal bool ShowsArrow => Tool == MarkupToolKind.Arrow || HasSelectedArrow();

    public IReadOnlyList<PdfMarkup> Selected => _selection.Items;

    internal bool ClaimKeyboard()
    {
        if (!_claimKeyboard)
        {
            return false;
        }

        _claimKeyboard = false;
        return true;
    }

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

    public ArrowEnds Ends
    {
        get => _ends;
        set => _ends = value;
    }

    public ArrowHead Head
    {
        get => _head;
        set => _head = value;
    }

    public double HeadSize
    {
        get => _headSize;
        set
        {
            if (!ArrowEnd.IsSize(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _headSize = value;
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
        DropSelection();
        _active = true;
        _textTool = false;
        _stampTool = false;
        _kind = kind;
    }

    public void BeginText(TextMarkupKind kind)
    {
        CancelDraft();
        Abandon();
        DropSelection();
        _active = true;
        _textTool = true;
        _stampTool = false;
        _textKind = kind;
    }

    public void BeginStamp(StampKind kind)
    {
        CancelDraft();
        Abandon();
        DropSelection();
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
        DropSelection();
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
        DropSelection();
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

    public bool Press(Point pagePoint, Size pageSize, int page, double handleSize)
    {
        _pressPoint = pagePoint;
        if (TryBeginStrokeEdit(pagePoint, page, handleSize))
        {
            _selecting = false;
            _dragging = true;
            return true;
        }

        if (!_active)
        {
            return false;
        }

        _selecting = false;
        _gesture = StrokeGesture.None;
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
            DropSelection();
            _session.Press(pagePoint, pageSize);
        }

        _dragging = true;
        return true;
    }

    public bool Move(Point pagePoint, Size pageSize)
    {
        if (!_dragging || _selecting)
        {
            return _dragging;
        }

        if (_gesture is StrokeGesture.PendingMove or StrokeGesture.PendingResize)
        {
            if (pagePoint == _pressPoint)
            {
                return true;
            }

            _gesture = _gesture == StrokeGesture.PendingMove ? StrokeGesture.Move : StrokeGesture.Resize;
        }

        if (_gesture == StrokeGesture.Move)
        {
            ApplyMove(pagePoint, pageSize);
            return true;
        }

        if (_gesture == StrokeGesture.Resize)
        {
            ApplyResize(pagePoint, pageSize);
            return true;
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
        if (_gesture is StrokeGesture.PendingMove or StrokeGesture.PendingResize)
        {
            ClearGesture();
            NoteSelection(_selection.Click(_pressPoint, page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>(), extend));
            return true;
        }

        if (_gesture == StrokeGesture.Move || _gesture == StrokeGesture.Resize)
        {
            ClearGesture();
            return true;
        }

        if (_selecting)
        {
            _selecting = false;
            NoteSelection(_selection.Click(_pressPoint, page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>(), extend));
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

        var markup = _session.Release(_kind, page, _color, _thickness, _opacity, _ends, _head, _headSize);
        if (markup is not null)
        {
            _store.Add(markup);
            DropSelection();
            return true;
        }

        NoteSelection(_selection.Click(_pressPoint, page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>(), extend));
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
        if (_gesture != StrokeGesture.None)
        {
            RestoreGesture();
        }

        _session.Cancel();
        _textSession.Cancel();
        _stampSession.Cancel();
        return true;
    }

    public void ClearSelection()
    {
        DropSelection();
    }

    public void SelectAt(Point pagePoint, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        NoteSelection(_selection.Click(pagePoint, _store.ForPage(page), extend));
    }

    public void SelectIn(Rect pageRect, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        NoteSelection(_selection.Rectangle(pageRect, _store.ForPage(page), extend));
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

        NoteSelection(true);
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

    public void ApplyEnds(ArrowEnds ends)
    {
        if (!HasSelectedArrow())
        {
            Ends = ends;
            return;
        }

        Edit((markup) => markup.With(ends, markup.Head, markup.HeadSize), (markup) => markup.Kind == MarkupKind.Arrow);
    }

    public void ApplyHead(ArrowHead head)
    {
        if (!HasSelectedArrow())
        {
            Head = head;
            return;
        }

        Edit((markup) => markup.With(markup.Ends, head, markup.HeadSize), (markup) => markup.Kind == MarkupKind.Arrow);
    }

    public void ApplyHeadSize(double headSize)
    {
        if (!ArrowEnd.IsSize(headSize))
        {
            throw new ArgumentOutOfRangeException(nameof(headSize));
        }

        if (!HasSelectedArrow())
        {
            HeadSize = headSize;
            return;
        }

        Edit((markup) => markup.With(markup.Ends, markup.Head, headSize), (markup) => markup.Kind == MarkupKind.Arrow);
    }

    public void SetDefaults(MarkupDefaultValues values)
    {
        Color = values.Color;
        Thickness = values.Thickness;
        Opacity = values.Opacity;
        Ends = values.Ends;
        Head = values.Head;
        HeadSize = values.HeadSize;
    }

    internal bool HasSelectedArrow()
    {
        foreach (var markup in _selection.Items)
        {
            if (markup.Kind == MarkupKind.Arrow)
            {
                return true;
            }
        }

        return false;
    }

    internal void CopyArrow(out ArrowEnds ends, out ArrowHead head, out double headSize)
    {
        foreach (var markup in _selection.Items)
        {
            if (markup.Kind != MarkupKind.Arrow)
            {
                continue;
            }

            ends = markup.Ends;
            head = markup.Head;
            headSize = markup.HeadSize;
            return;
        }

        ends = _ends;
        head = _head;
        headSize = _headSize;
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
        if (page >= 1 && _dragging && !_selecting && _gesture == StrokeGesture.None)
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
                draft = _session.Draft(_kind, page, _color, _thickness, _opacity, _ends, _head, _headSize);
            }
        }

        overlay.Show(strokes, text, stamps, draft, textDraft, stampDraft, _selection.Items.ToArray(), zoom);
    }

    private bool TryBeginStrokeEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || page < 1)
        {
            return false;
        }

        var markups = _store.ForPage(page);
        if (TryHitSelectedHandle(markups, pagePoint, handleSize, out var handle))
        {
            var resizing = new List<PdfMarkup>();
            foreach (var markup in _selection.Items)
            {
                if (markup.Page == page && markup.HasHandle(handle))
                {
                    resizing.Add(markup);
                }
            }

            if (resizing.Count == 0)
            {
                return false;
            }

            BeginGesture(resizing, StrokeGesture.PendingResize);
            _handle = handle;
            return true;
        }

        if (MarkupSelection.Hit(pagePoint, markups) is PdfMarkup body && _selection.Items.Contains(body))
        {
            var moving = new List<PdfMarkup>();
            foreach (var markup in _selection.Items)
            {
                if (markup.Page == page)
                {
                    moving.Add(markup);
                }
            }

            if (moving.Count == 0)
            {
                return false;
            }

            BeginGesture(moving, StrokeGesture.PendingMove);
            return true;
        }

        return false;
    }

    private bool TryHitSelectedHandle(IReadOnlyList<PdfMarkup> markups, Point pagePoint, double handleSize, out MarkupHandle handle)
    {
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            var candidate = markups[index];
            if (_selection.Items.Contains(candidate) && MarkupSession.TryHitHandle(candidate, pagePoint, handleSize, out handle))
            {
                return true;
            }
        }

        handle = default;
        return false;
    }

    private void BeginGesture(IReadOnlyList<PdfMarkup> markups, StrokeGesture gesture)
    {
        _gestureOriginal.Clear();
        _gestureCurrent.Clear();
        foreach (var markup in markups)
        {
            _gestureOriginal.Add(markup);
            _gestureCurrent.Add(markup);
        }

        _gesture = gesture;
    }

    private void ApplyMove(Point pagePoint, Size pageSize)
    {
        var delta = ClampDelta(_gestureOriginal, pagePoint - _pressPoint, pageSize);
        for (var index = 0; index < _gestureOriginal.Count; index++)
        {
            ReplaceGesture(index, _gestureOriginal[index].With(delta));
        }
    }

    private void ApplyResize(Point pagePoint, Size pageSize)
    {
        var delta = pagePoint - _pressPoint;
        for (var index = 0; index < _gestureOriginal.Count; index++)
        {
            ReplaceGesture(index, _gestureOriginal[index].With(_handle, delta, pageSize));
        }
    }

    private void ReplaceGesture(int index, PdfMarkup updated)
    {
        var current = _gestureCurrent[index];
        if (ReferenceEquals(current, updated))
        {
            return;
        }

        Replace(current, updated);
        _gestureCurrent[index] = updated;
    }

    private void ClearGesture()
    {
        _gesture = StrokeGesture.None;
        _gestureOriginal.Clear();
        _gestureCurrent.Clear();
    }

    private void RestoreGesture()
    {
        for (var index = 0; index < _gestureOriginal.Count; index++)
        {
            var original = _gestureOriginal[index];
            var current = _gestureCurrent[index];
            if (ReferenceEquals(original, current))
            {
                continue;
            }

            Replace(current, original);
        }

        ClearGesture();
    }

    private static Vector ClampDelta(IReadOnlyList<PdfMarkup> markups, Vector delta, Size pageSize)
    {
        var dx = delta.X;
        var dy = delta.Y;
        foreach (var markup in markups)
        {
            dx = ClampShift(markup.Start.X, markup.End.X, dx, pageSize.Width);
            dy = ClampShift(markup.Start.Y, markup.End.Y, dy, pageSize.Height);
        }

        return new Vector(dx, dy);
    }

    private static double ClampShift(double first, double second, double delta, double limit)
    {
        var low = Math.Min(first, second);
        var high = Math.Max(first, second);
        if (low + delta < 0)
        {
            delta = -low;
        }

        if (high + delta > limit)
        {
            delta = limit - high;
        }

        return delta;
    }

    private void DropSelection()
    {
        NoteSelection(_selection.Clear());
    }

    private void NoteSelection(bool changed)
    {
        if (changed)
        {
            _claimKeyboard = true;
        }
    }

    private void Edit(Func<PdfMarkup, PdfMarkup> update, Func<PdfMarkup, bool>? include = null)
    {
        foreach (var markup in _selection.Items.ToArray())
        {
            if (include is not null && !include(markup))
            {
                continue;
            }

            Replace(markup, update(markup));
        }
    }

    private void Replace(PdfMarkup current, PdfMarkup updated)
    {
        _store.Replace(current, updated);
        _selection.Replace(current, updated);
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
