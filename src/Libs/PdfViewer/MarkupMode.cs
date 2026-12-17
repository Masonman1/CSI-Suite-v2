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
    private readonly CalloutSession _calloutSession = new();
    private readonly MarkupStore _store = new();
    private readonly MarkupSelection _selection = new();
    private readonly MarkupSelection<CalloutMarkup> _callouts = new(CalloutLayout.Hits, CalloutLayout.Hits);
    private readonly List<CalloutMarkup> _calloutOriginal = new();
    private readonly List<CalloutMarkup> _calloutCurrent = new();
    private enum CalloutPhase
    {
        Box,
        Leader,
        Extra
    }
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
    private bool _calloutTool;
    private CalloutPhase _calloutPhase = CalloutPhase.Box;
    private Point _calloutStart;
    private Point _calloutEnd;
    private CalloutMarkup? _leaderTarget;
    private CalloutGrip _calloutGrip;
    private MarkupKind _kind = MarkupKind.Line;
    private TextMarkupKind _textKind = TextMarkupKind.Typewriter;
    private StampKind? _stampKind;
    private BitmapSource? _stampImage;
    private TextMarkup? _pending;
    private TextMarkup? _editing;
    private CalloutMarkup? _editingCallout;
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

            if (_calloutTool)
            {
                return MarkupToolKind.Callout;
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

    internal bool ShowsArrow => Tool == MarkupToolKind.Arrow || HasSelectedArrow() || ShowsCallout;

    internal bool ShowsCallout => Tool == MarkupToolKind.Callout || HasSelectedCallout();

    internal bool HasMarkupSelection => _selection.Items.Count > 0 || _callouts.Items.Count > 0;

    public IReadOnlyList<PdfMarkup> Selected => _selection.Items;

    public IReadOnlyList<CalloutMarkup> SelectedCallouts => _callouts.Items;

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
        _calloutTool = false;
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
        _calloutTool = false;
        _textKind = kind;
    }

    public void BeginCallout()
    {
        CancelDraft();
        Abandon();
        DropSelection();
        _active = true;
        _textTool = false;
        _stampTool = false;
        _calloutTool = true;
        _calloutPhase = CalloutPhase.Box;
        _leaderTarget = null;
    }

    public void BeginStamp(StampKind kind)
    {
        CancelDraft();
        Abandon();
        DropSelection();
        _active = true;
        _textTool = false;
        _stampTool = true;
        _calloutTool = false;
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
        _calloutTool = false;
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
        _leaderTarget = null;
        _calloutPhase = CalloutPhase.Box;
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

    public IReadOnlyList<CalloutMarkup> CalloutsOn(int page)
    {
        return _store.CalloutsForPage(page);
    }

    public bool TryEdit(Point pagePoint, int page, out TextMarkup markup)
    {
        markup = null!;
        if (page < 1)
        {
            return false;
        }

        if (_calloutTool && _calloutPhase != CalloutPhase.Leader && HitCalloutBox(pagePoint, page) is CalloutMarkup callout)
        {
            _editingCallout = callout;
            _leaderTarget = callout;
            _pending = null;
            SelectCallout(callout, extend: false);
            markup = CalloutText(callout);
            return true;
        }

        if (!_textTool)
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
        if (TryBeginStrokeEdit(pagePoint, page, handleSize) || TryBeginCalloutEdit(pagePoint, page, handleSize))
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
        if (_calloutTool)
        {
            _calloutSession.Press(pagePoint, pageSize);
        }
        else if (_textTool)
        {
            _textSession.Press(pagePoint, pageSize);
        }
        else if (_stampTool)
        {
            _stampSession.Press(pagePoint, pageSize);
        }
        else if (page >= 1 && _selection.Hit(pagePoint, _store.ForPage(page)) is not null)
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

        if (_calloutTool)
        {
            _calloutSession.Move(pagePoint, pageSize);
        }
        else if (_textTool)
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
            SelectAt(_pressPoint, page, extend);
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
            SelectAt(_pressPoint, page, extend);
            return true;
        }

        if (_calloutTool)
        {
            ReleaseCallout(page);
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

        SelectAt(_pressPoint, page, extend);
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

        if (_editingCallout is CalloutMarkup callout)
        {
            _pending = null;
            _editing = null;
            if (text.Length > 0)
            {
                ReplaceCallout(callout, callout.With(text));
            }

            _editingCallout = null;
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
        _editingCallout = null;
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
        _calloutSession.Cancel();
        _calloutPhase = CalloutPhase.Box;
        _leaderTarget = null;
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

        var strokes = _store.ForPage(page);
        var callout = _callouts.Hit(pagePoint, _store.CalloutsForPage(page));
        if (callout is not null && _selection.Hit(pagePoint, strokes) is null)
        {
            SelectCallout(callout, extend);
            return;
        }

        var cleared = !extend && _callouts.Clear();
        NoteSelection(cleared || _selection.Click(pagePoint, strokes, extend));
    }

    public void SelectIn(Rect pageRect, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        NoteSelection(_callouts.Rectangle(pageRect, _store.CalloutsForPage(page), extend) || _selection.Rectangle(pageRect, _store.ForPage(page), extend));
    }

    public bool DeleteSelected()
    {
        var selected = _selection.Take();
        var callouts = _callouts.Take();
        if (selected.Count == 0 && callouts.Count == 0)
        {
            return false;
        }

        foreach (var markup in selected)
        {
            _store.Remove(markup);
        }

        foreach (var markup in callouts)
        {
            _store.Remove(markup);
            if (ReferenceEquals(_leaderTarget, markup))
            {
                _leaderTarget = null;
                _calloutPhase = CalloutPhase.Box;
            }

            if (ReferenceEquals(_editingCallout, markup))
            {
                _editingCallout = null;
            }
        }

        NoteSelection(true);
        return true;
    }

    public void ApplyColor(Color color)
    {
        if (!HasMarkupSelection)
        {
            Color = color;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(color, markup.Thickness, markup.Opacity), Replace);
        Edit(_callouts.Items, (markup) => markup.With(color, markup.Thickness, markup.Opacity), ReplaceCallout);
    }

    public void ApplyThickness(double thickness)
    {
        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (!HasMarkupSelection)
        {
            Thickness = thickness;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(markup.Color, thickness, markup.Opacity), Replace);
        Edit(_callouts.Items, (markup) => markup.With(markup.Color, thickness, markup.Opacity), ReplaceCallout);
    }

    public void ApplyOpacity(double opacity)
    {
        if (!PdfMarkup.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (!HasMarkupSelection)
        {
            Opacity = opacity;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(markup.Color, markup.Thickness, opacity), Replace);
        Edit(_callouts.Items, (markup) => markup.With(markup.Color, markup.Thickness, opacity), ReplaceCallout);
    }

    public void ApplyEnds(ArrowEnds ends)
    {
        if (!HasSelectedArrow() && !HasSelectedCallout())
        {
            Ends = ends;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(ends, markup.Head, markup.HeadSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
        Edit(_callouts.Items, (markup) => markup.With(ends, markup.Head, markup.HeadSize), ReplaceCallout);
    }

    public void ApplyHead(ArrowHead head)
    {
        if (!HasSelectedArrow() && !HasSelectedCallout())
        {
            Head = head;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(markup.Ends, head, markup.HeadSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
        Edit(_callouts.Items, (markup) => markup.With(markup.Ends, head, markup.HeadSize), ReplaceCallout);
    }

    public void ApplyHeadSize(double headSize)
    {
        if (!ArrowEnd.IsSize(headSize))
        {
            throw new ArgumentOutOfRangeException(nameof(headSize));
        }

        if (!HasSelectedArrow() && !HasSelectedCallout())
        {
            HeadSize = headSize;
            return;
        }

        Edit(_selection.Items, (markup) => markup.With(markup.Ends, markup.Head, headSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
        Edit(_callouts.Items, (markup) => markup.With(markup.Ends, markup.Head, headSize), ReplaceCallout);
    }

    public void ApplyFontSize(double fontSize)
    {
        if (!TextMarkup.IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        if (!HasSelectedCallout())
        {
            FontSize = fontSize;
            return;
        }

        Edit(_callouts.Items, (markup) => markup.With(fontSize), ReplaceCallout);
    }

    public void SetDefaults(MarkupDefaultValues values)
    {
        Color = values.Color;
        Thickness = values.Thickness;
        Opacity = values.Opacity;
        Ends = values.Ends;
        Head = values.Head;
        HeadSize = values.HeadSize;
        FontSize = values.FontSize;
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

    internal bool HasSelectedCallout()
    {
        return _callouts.Items.Count > 0;
    }

    internal void CopyEditorStyle(out double fontSize, out Color color)
    {
        if (_editingCallout is CalloutMarkup callout)
        {
            fontSize = callout.FontSize;
            color = callout.Color;
            return;
        }

        fontSize = _fontSize;
        color = _color;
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
        var callouts = page >= 1 ? _store.CalloutsForPage(page) : Array.Empty<CalloutMarkup>();
        PdfMarkup? draft = null;
        TextMarkup? textDraft = null;
        StampMarkup? stampDraft = null;
        CalloutMarkup? calloutDraft = null;
        if (page >= 1 && _dragging && !_selecting && _gesture == StrokeGesture.None)
        {
            if (_calloutTool)
            {
                calloutDraft = CalloutDraft(page);
            }
            else if (_textTool)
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

        overlay.Show(
            strokes,
            text,
            stamps,
            callouts,
            draft,
            textDraft,
            stampDraft,
            calloutDraft,
            _selection.Items.ToArray(),
            _callouts.Items.ToArray(),
            zoom);
    }

    private bool TryBeginStrokeEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || _calloutTool || page < 1)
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

        if (_selection.Hit(pagePoint, markups) is PdfMarkup body && _selection.Items.Contains(body))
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
        if (_calloutOriginal.Count > 0)
        {
            ApplyCalloutMove(pagePoint, pageSize);
            return;
        }

        var delta = ClampDelta(_gestureOriginal, pagePoint - _pressPoint, pageSize);
        for (var index = 0; index < _gestureOriginal.Count; index++)
        {
            ReplaceGesture(index, _gestureOriginal[index].With(delta));
        }
    }

    private void ApplyResize(Point pagePoint, Size pageSize)
    {
        if (_calloutOriginal.Count > 0)
        {
            var calloutDelta = pagePoint - _pressPoint;
            for (var index = 0; index < _calloutOriginal.Count; index++)
            {
                ReplaceCalloutGesture(index, _calloutOriginal[index].With(_calloutGrip, calloutDelta, pageSize));
            }

            return;
        }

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
        _calloutOriginal.Clear();
        _calloutCurrent.Clear();
    }

    private void RestoreGesture()
    {
        if (_calloutOriginal.Count > 0)
        {
            for (var index = 0; index < _calloutOriginal.Count; index++)
            {
                var original = _calloutOriginal[index];
                var current = _calloutCurrent[index];
                if (ReferenceEquals(original, current))
                {
                    continue;
                }

                ReplaceCallout(current, original);
            }

            ClearGesture();
            return;
        }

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
        var cleared = _callouts.Clear();
        NoteSelection(_selection.Clear() || cleared);
    }

    private void NoteSelection(bool changed)
    {
        if (changed)
        {
            _claimKeyboard = true;
        }
    }

    private static void Edit<T>(IReadOnlyList<T> items, Func<T, T> update, Action<T, T> replace, Func<T, bool>? include = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(replace);
        foreach (var markup in items.ToArray())
        {
            if (include is not null && !include(markup))
            {
                continue;
            }

            replace(markup, update(markup));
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

    private void ReleaseCallout(int page)
    {
        var moved = _calloutSession.Moved;
        if (_calloutPhase == CalloutPhase.Leader)
        {
            if (_calloutSession.ReleasePoint(out var tip)
                && CalloutLayout.HasLength(new Rect(_calloutStart, _calloutEnd), tip))
            {
                var created = new CalloutMarkup(
                    page,
                    _calloutStart,
                    _calloutEnd,
                    string.Empty,
                    _fontSize,
                    _color,
                    _thickness,
                    _opacity,
                    _ends,
                    _head,
                    _headSize,
                    new[] { tip });
                _store.Add(created);
                _calloutPhase = CalloutPhase.Extra;
                _leaderTarget = created;
                SelectCallout(created, extend: false);
            }

            return;
        }

        if (_calloutPhase == CalloutPhase.Extra && !moved)
        {
            if (_calloutSession.ReleasePoint(out var tip)
                && _leaderTarget is CalloutMarkup target
                && CalloutLayout.HasLength(new Rect(target.Start, target.End), tip))
            {
                ReplaceCallout(target, target.WithTip(tip));
            }

            return;
        }

        if (_calloutSession.ReleaseBox(out var start, out var end))
        {
            _calloutStart = start;
            _calloutEnd = end;
            _calloutPhase = CalloutPhase.Leader;
            _leaderTarget = null;
        }
    }

    private CalloutMarkup? CalloutDraft(int page)
    {
        if (!_calloutSession.IsDragging)
        {
            return null;
        }

        if (_calloutPhase == CalloutPhase.Leader)
        {
            return new CalloutMarkup(
                page,
                _calloutStart,
                _calloutEnd,
                string.Empty,
                _fontSize,
                _color,
                _thickness,
                _opacity,
                _ends,
                _head,
                _headSize,
                new[] { _calloutSession.Current });
        }

        if (_calloutPhase == CalloutPhase.Extra && !_calloutSession.Moved)
        {
            return null;
        }

        if (!_calloutSession.TryBox(out var start, out var end))
        {
            return null;
        }

        return new CalloutMarkup(
            page,
            start,
            end,
            string.Empty,
            _fontSize,
            _color,
            _thickness,
            _opacity,
            _ends,
            _head,
            _headSize,
            Array.Empty<Point>());
    }

    private bool TryBeginCalloutEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || page < 1)
        {
            return false;
        }

        var markups = _store.CalloutsForPage(page);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            var candidate = markups[index];
            if (!_callouts.Items.Contains(candidate))
            {
                continue;
            }

            if (!CalloutLayout.TryHitHandle(candidate, pagePoint, handleSize, out var grip))
            {
                continue;
            }

            var resizing = new List<CalloutMarkup>();
            foreach (var markup in _callouts.Items)
            {
                if (markup.Page == page && markup.HasGrip(grip))
                {
                    resizing.Add(markup);
                }
            }

            if (resizing.Count == 0)
            {
                return false;
            }

            BeginCalloutGesture(resizing, StrokeGesture.PendingResize);
            _calloutGrip = grip;
            return true;
        }

        if (_callouts.Hit(pagePoint, markups) is CalloutMarkup body && _callouts.Items.Contains(body))
        {
            var moving = new List<CalloutMarkup>();
            foreach (var markup in _callouts.Items)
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

            BeginCalloutGesture(moving, StrokeGesture.PendingMove);
            return true;
        }

        return false;
    }

    private void BeginCalloutGesture(IReadOnlyList<CalloutMarkup> markups, StrokeGesture gesture)
    {
        _gestureOriginal.Clear();
        _gestureCurrent.Clear();
        _calloutOriginal.Clear();
        _calloutCurrent.Clear();
        foreach (var markup in markups)
        {
            _calloutOriginal.Add(markup);
            _calloutCurrent.Add(markup);
        }

        _gesture = gesture;
    }

    private void ApplyCalloutMove(Point pagePoint, Size pageSize)
    {
        var delta = pagePoint - _pressPoint;
        var dx = delta.X;
        var dy = delta.Y;
        foreach (var markup in _calloutOriginal)
        {
            dx = ClampShift(markup.Start.X, markup.End.X, dx, pageSize.Width);
            dy = ClampShift(markup.Start.Y, markup.End.Y, dy, pageSize.Height);
            foreach (var tip in markup.Leaders)
            {
                dx = ClampShift(tip.X, tip.X, dx, pageSize.Width);
                dy = ClampShift(tip.Y, tip.Y, dy, pageSize.Height);
            }
        }

        var shift = new Vector(dx, dy);
        for (var index = 0; index < _calloutOriginal.Count; index++)
        {
            ReplaceCalloutGesture(index, _calloutOriginal[index].With(shift));
        }
    }

    private void ReplaceCalloutGesture(int index, CalloutMarkup updated)
    {
        var current = _calloutCurrent[index];
        if (ReferenceEquals(current, updated))
        {
            return;
        }

        ReplaceCallout(current, updated);
        _calloutCurrent[index] = updated;
    }

    private void SelectCallout(CalloutMarkup markup, bool extend)
    {
        _callouts.Select(markup, extend);
        if (!extend)
        {
            _selection.Clear();
        }

        NoteSelection(true);
    }

    private CalloutMarkup? HitCalloutBox(Point pagePoint, int page)
    {
        var markups = _store.CalloutsForPage(page);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            if (CalloutLayout.HitsBox(markups[index], pagePoint))
            {
                return markups[index];
            }
        }

        return null;
    }

    private void ReplaceCallout(CalloutMarkup current, CalloutMarkup updated)
    {
        _store.Replace(current, updated);
        _callouts.Replace(current, updated);

        if (ReferenceEquals(_leaderTarget, current))
        {
            _leaderTarget = updated;
        }

        if (ReferenceEquals(_editingCallout, current))
        {
            _editingCallout = updated;
        }

        var gesture = _calloutCurrent.IndexOf(current);
        if (gesture >= 0)
        {
            _calloutCurrent[gesture] = updated;
        }
    }

    private static TextMarkup CalloutText(CalloutMarkup markup)
    {
        return new TextMarkup(
            TextMarkupKind.TextBox,
            markup.Page,
            markup.Start,
            markup.End,
            markup.Text,
            markup.FontSize,
            markup.Color);
    }
}
