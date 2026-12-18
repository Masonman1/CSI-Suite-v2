using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class MarkupMode
{
    public const double DefaultThickness = 3;
    public const double DefaultOpacity = PdfMarkup.MaximumOpacity;

    private readonly MarkupSession _session = new();
    private readonly TextMarkupSession _textSession = new();
    private readonly StampMarkupSession _stampSession = new();
    private readonly CalloutSession _calloutSession = new();
    private readonly CloudSession _cloudSession = new();
    private readonly MarkupStore _store = new();
    private readonly MarkupSelection _selection = new();
    private readonly MarkupSelection<CalloutMarkup> _callouts = new(CalloutLayout.Hits, CalloutLayout.Hits);
    private readonly MarkupSelection<CloudMarkup> _clouds = new(CloudLayout.Hits, CloudLayout.Hits);
    private readonly MarkupSelection<TextMarkup> _texts = new(TextMarkupLayout.Hits, TextMarkupLayout.Hits);
    private readonly MarkupSelection<StampMarkup> _stampSelection = new(StampMarkupLayout.Hits, StampMarkupLayout.Hits);
    private readonly MarkupGesture<PdfMarkup> _strokeGesture;
    private readonly MarkupGesture<CalloutMarkup> _calloutGesture;
    private readonly MarkupGesture<CloudMarkup> _cloudGesture;
    private readonly MarkupGesture<StampMarkup> _stampGesture;
    private readonly MarkupGesture<TextMarkup> _textGesture;
    private enum CalloutPhase
    {
        Tip,
        Elastic,
        Leader
    }
    private enum StrokeGesture
    {
        None,
        PendingMove,
        Move,
        PendingResize,
        Resize
    }

    private Action<Vector, Size>? _moveGesture;
    private Action<Vector, Size>? _resizeGesture;
    private bool _active;

    public MarkupMode()
    {
        _strokeGesture = new MarkupGesture<PdfMarkup>(Replace);
        _calloutGesture = new MarkupGesture<CalloutMarkup>(ReplaceCallout);
        _cloudGesture = new MarkupGesture<CloudMarkup>(ReplaceCloud);
        _stampGesture = new MarkupGesture<StampMarkup>(ReplaceStamp);
        _textGesture = new MarkupGesture<TextMarkup>(ReplaceText);
    }
    private bool _dragging;
    private bool _selecting;
    private StrokeGesture _gesture;
    private MarkupHandle _handle;
    private Point _pressPoint;
    private bool _textTool;
    private bool _stampTool;
    private bool _calloutTool;
    private bool _cloudTool;
    private bool _cloudFreeform;
    private CalloutPhase _calloutPhase = CalloutPhase.Tip;
    private Point _arrowTip;
    private CalloutGrip _calloutGrip;
    private CalloutMarkup? _leaderTarget;
    private CalloutMarkup? _freshCallout;
    private MarkupKind _kind = MarkupKind.Line;
    private TextMarkupKind _textKind = TextMarkupKind.Typewriter;
    private StampKind? _stampKind;
    private BitmapSource? _stampImage;
    private byte[]? _stampPdf;
    private DrawingImage? _stampDrawing;
    private Size _stampPageSize;
    private TextMarkup? _pending;
    private TextMarkup? _editing;
    private TextMarkup? _typewriterEdit;
    private int _clickCount;
    private CalloutMarkup? _editingCallout;
    private int _epoch;
    private readonly Dictionary<MarkupToolKind, MarkupDefaultValues> _byTool = new();
    private Color _color = Colors.Red;
    private Color _textColor = Colors.Black;
    private Color _fillColor = Colors.Transparent;
    private double _fillOpacity;
    private double _thickness = DefaultThickness;
    private double _opacity = DefaultOpacity;
    private ArrowEnds _ends = ArrowEnds.End;
    private ArrowHead _head = ArrowHead.Filled;
    private double _headSize = ArrowEnd.DefaultSize;
    private double _fontSize = TextMarkup.DefaultFontSize;
    private TextStyle _style = MarkupDefaults.TextStyleFallback();
    private CloudShape _shape = CloudShape.Rectangular;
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

            if (_cloudTool)
            {
                return MarkupToolKind.Cloud;
            }

            if (_textTool)
            {
                return _textKind == TextMarkupKind.TextBox
                    ? MarkupToolKind.TextBox
                    : MarkupToolKind.Typewriter;
            }

            if (_stampTool)
            {
                if (_stampPdf is not null)
                {
                    return MarkupToolKind.Pdf;
                }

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
                MarkupKind.Highlight => MarkupToolKind.Highlight,
                _ => MarkupToolKind.Rectangle,
            };
        }
    }

    internal bool HasMarkupSelection => _selection.Items.Count > 0 || _callouts.Items.Count > 0 || _clouds.Items.Count > 0 || _texts.Items.Count > 0 || _stampSelection.Items.Count > 0;

    public IReadOnlyList<PdfMarkup> Selected => _selection.Items;

    public IReadOnlyList<CalloutMarkup> SelectedCallouts => _callouts.Items;

    public IReadOnlyList<TextMarkup> SelectedText => _texts.Items;

    public IReadOnlyList<CloudMarkup> SelectedClouds => _clouds.Items;

    public IReadOnlyList<StampMarkup> SelectedStamps => _stampSelection.Items;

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

    public Color TextColor
    {
        get => _textColor;
        set => _textColor = value;
    }

    public Color FillColor
    {
        get => _fillColor;
        set => _fillColor = value;
    }

    public double FillOpacity
    {
        get => _fillOpacity;
        set
        {
            if (!PdfMarkup.IsOpacity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _fillOpacity = value;
        }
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

    public TextStyle Style
    {
        get => _style;
        set
        {
            if (!value.IsValid)
            {
                throw new ArgumentException("Text style is invalid.", nameof(value));
            }

            _style = value;
        }
    }

    public CloudShape Shape
    {
        get => _shape;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _shape = value;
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
        _cloudTool = false;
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
        _cloudTool = false;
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
        _cloudTool = false;
        _calloutPhase = CalloutPhase.Tip;
        _calloutSession.Cancel();
    }

    public void BeginCloud()
    {
        CancelDraft();
        Abandon();
        DropSelection();
        _active = true;
        _textTool = false;
        _stampTool = false;
        _calloutTool = false;
        _cloudTool = true;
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
        _cloudTool = false;
        _stampKind = kind;
        _stampImage = null;
        _stampPdf = null;
        _stampDrawing = null;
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
        _cloudTool = false;
        _stampKind = null;
        _stampImage = frozen;
        _stampPdf = null;
        _stampDrawing = null;
    }

    public void BeginPdfStamp(byte[] pdf, DrawingImage drawing, Size pageSize)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(drawing);
        if (pdf.Length == 0 || !(pageSize.Width > 0) || !(pageSize.Height > 0))
        {
            throw new ArgumentException("Stamp PDF is required.", nameof(pdf));
        }

        CancelDraft();
        Abandon();
        DropSelection();
        _active = true;
        _textTool = false;
        _stampTool = true;
        _calloutTool = false;
        _cloudTool = false;
        _stampKind = null;
        _stampImage = null;
        _stampPdf = pdf;
        _stampDrawing = drawing;
        _stampPageSize = pageSize;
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
        _calloutPhase = CalloutPhase.Tip;
        _freshCallout = null;
        _store.Clear();
        return ended;
    }

    internal byte[] WriteStore(byte[] pdf)
    {
        return PdfMarkupFile.Write(pdf, _store);
    }

    internal void ReadStore(byte[] pdf)
    {
        PdfMarkupFile.ReadInto(pdf, _store);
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

    public IReadOnlyList<CloudMarkup> CloudsOn(int page)
    {
        return _store.CloudsForPage(page);
    }

    public bool TryEdit(Point pagePoint, int page, out TextMarkup markup)
    {
        markup = null!;
        if (page < 1)
        {
            return false;
        }

        if (_calloutTool && _calloutPhase == CalloutPhase.Tip && HitCalloutBox(pagePoint, page) is CalloutMarkup callout)
        {
            _editingCallout = callout;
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

            if (markups[index].Kind == TextMarkupKind.Typewriter)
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

    public bool Press(Point pagePoint, Size pageSize, int page, double handleSize, int clickCount)
    {
        _pressPoint = pagePoint;
        _clickCount = clickCount;
        _typewriterEdit = null;
        if (_calloutPhase == CalloutPhase.Leader)
        {
            _selecting = false;
            _gesture = StrokeGesture.None;
            _calloutSession.Move(pagePoint, pageSize);
            _dragging = true;
            return true;
        }

        if (!(_calloutTool && _calloutPhase == CalloutPhase.Elastic) && (TryBeginStrokeEdit(pagePoint, page, handleSize) || TryBeginCalloutEdit(pagePoint, page, handleSize) || TryBeginCloudEdit(pagePoint, page, handleSize) || TryBeginStampEdit(pagePoint, page, handleSize) || TryBeginTypewriterMove(pagePoint, page)))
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
            if (_calloutPhase == CalloutPhase.Elastic)
            {
                _calloutSession.Move(pagePoint, pageSize);
            }
            else
            {
                _calloutSession.Begin(pagePoint, pageSize);
            }
        }
        else if (_cloudTool)
        {
            if (page >= 1 && _clouds.Hit(pagePoint, _store.CloudsForPage(page)) is not null)
            {
                _selecting = true;
            }
            else
            {
                DropSelection();
                _cloudFreeform = _shape == CloudShape.Freeform;
                if (_cloudFreeform)
                {
                    _cloudSession.Press(pagePoint, pageSize);
                }
                else
                {
                    _session.Press(pagePoint, pageSize);
                }
            }
        }
        else if (_textTool)
        {
            if (_textKind == TextMarkupKind.Typewriter && HitTypewriter(pagePoint, page) is not null)
            {
                _selecting = true;
            }
            else
            {
                if (_textKind == TextMarkupKind.Typewriter)
                {
                    DropSelection();
                }

                _textSession.Press(pagePoint, pageSize);
            }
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
        if (TrackCallout(pagePoint, pageSize) && (!_dragging || _selecting))
        {
            return true;
        }

        if (TrackLeader(pagePoint, pageSize) && !_dragging)
        {
            return true;
        }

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

        if (_calloutPhase == CalloutPhase.Leader)
        {
            _calloutSession.Move(pagePoint, pageSize);
            return true;
        }

        if (_calloutTool)
        {
            if (_calloutPhase != CalloutPhase.Elastic)
            {
                _calloutSession.Move(pagePoint, pageSize);
            }
        }
        else if (_cloudTool)
        {
            if (_cloudFreeform)
            {
                _cloudSession.Move(pagePoint, pageSize);
            }
            else
            {
                _session.Move(pagePoint, pageSize);
            }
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

    public bool Release(int page, bool extend, IReadOnlyList<Rect> glyphs)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        if (_calloutPhase == CalloutPhase.Leader)
        {
            PlaceAddedLeader();
            return true;
        }

        if (_gesture is StrokeGesture.PendingMove or StrokeGesture.PendingResize)
        {
            var edit = _clickCount >= 2;
            ClearGesture();
            SelectAt(_pressPoint, page, extend);
            if (edit)
            {
                NoteTypewriterEdit(page);
            }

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

        if (_cloudTool)
        {
            ReleaseCloud(page, extend);
            return true;
        }

        if (_textTool)
        {
            _pending = _textSession.Release(_textKind, page, _color, _fontSize, _style);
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

        if (_kind == MarkupKind.Highlight)
        {
            ReleaseHighlight(page, extend, glyphs);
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

    public TextMarkup? TakeTypewriterEdit()
    {
        var markup = _typewriterEdit;
        _typewriterEdit = null;
        if (markup is null)
        {
            return null;
        }

        _editing = markup;
        _pending = null;
        return markup;
    }

    public void Commit(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_editingCallout is CalloutMarkup callout)
        {
            _pending = null;
            _editing = null;
            _freshCallout = null;
            if (text.Length > 0)
            {
                ReplaceCallout(callout, callout.With(text));
            }

            _editingCallout = null;
            return;
        }

        if (text.Length == 0)
        {
            Abandon();
            return;
        }

        if (_editing is TextMarkup existing)
        {
            var updated = existing.With(text, _fontSize, _color).With(_style);
            _editing = null;
            ReplaceText(existing, updated);
            return;
        }

        if (_pending is TextMarkup placement)
        {
            _store.Add(new TextMarkup(placement.Kind, placement.Page, placement.Start, placement.End, text, _fontSize, _color, _style));
            _pending = null;
        }
    }

    public void Abandon()
    {
        _pending = null;
        _editing = null;
        if (_freshCallout is CalloutMarkup fresh)
        {
            RemoveCallout(fresh);
        }

        _freshCallout = null;
        _editingCallout = null;
        _epoch++;
    }

    public bool CancelDraft()
    {
        var drafting = _calloutPhase is CalloutPhase.Elastic or CalloutPhase.Leader;
        if (!_dragging && !drafting)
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
        _cloudSession.Cancel();
        _calloutPhase = CalloutPhase.Tip;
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
        var strokeHit = _selection.Hit(pagePoint, strokes);
        if (strokeHit is null && _callouts.Hit(pagePoint, _store.CalloutsForPage(page)) is CalloutMarkup callout)
        {
            SelectCallout(callout, extend);
            return;
        }

        if (strokeHit is null && _clouds.Hit(pagePoint, _store.CloudsForPage(page)) is CloudMarkup cloud)
        {
            SelectCloud(cloud, extend);
            return;
        }

        if (strokeHit is null && _texts.Hit(pagePoint, _store.TextForPage(page)) is TextMarkup textMarkup)
        {
            SelectText(textMarkup, extend);
            return;
        }

        if (strokeHit is null && _stampSelection.Hit(pagePoint, _store.StampsForPage(page)) is StampMarkup stampMarkup)
        {
            SelectStamp(stampMarkup, extend);
            return;
        }

        var clearedCallouts = !extend && _callouts.Clear();
        var clearedClouds = !extend && _clouds.Clear();
        var clearedText = !extend && _texts.Clear();
        var clearedStamps = !extend && _stampSelection.Clear();
        NoteSelection(clearedCallouts || clearedClouds || clearedText || clearedStamps || _selection.Click(pagePoint, strokes, extend));
    }

    public void SelectIn(Rect pageRect, int page, bool extend)
    {
        if (page < 1)
        {
            return;
        }

        var changed = _callouts.Rectangle(pageRect, _store.CalloutsForPage(page), extend);
        changed = _clouds.Rectangle(pageRect, _store.CloudsForPage(page), extend) || changed;
        changed = _texts.Rectangle(pageRect, _store.TextForPage(page), extend) || changed;
        changed = _stampSelection.Rectangle(pageRect, _store.StampsForPage(page), extend) || changed;
        changed = _selection.Rectangle(pageRect, _store.ForPage(page), extend) || changed;
        NoteSelection(changed);
    }

    public bool DeleteSelected()
    {
        var selected = _selection.Take();
        var callouts = _callouts.Take();
        var clouds = _clouds.Take();
        var texts = _texts.Take();
        var stamps = _stampSelection.Take();
        if (selected.Count == 0 && callouts.Count == 0 && clouds.Count == 0 && texts.Count == 0 && stamps.Count == 0)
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
            if (ReferenceEquals(_freshCallout, markup))
            {
                _freshCallout = null;
            }

            if (ReferenceEquals(_editingCallout, markup))
            {
                _editingCallout = null;
            }

            if (ReferenceEquals(_leaderTarget, markup))
            {
                _leaderTarget = null;
                _calloutPhase = CalloutPhase.Tip;
                _calloutSession.Cancel();
            }
        }

        foreach (var markup in clouds)
        {
            _store.Remove(markup);
        }

        foreach (var markup in texts)
        {
            _store.Remove(markup);
            if (ReferenceEquals(_editing, markup))
            {
                _editing = null;
            }
        }

        foreach (var markup in stamps)
        {
            _store.Remove(markup);
        }

        NoteSelection(true);
        return true;
    }

    public void ApplyColor(Color color)
    {
        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(color, markup.Thickness, markup.Opacity), Replace);
            Edit(_callouts.Items, (markup) => markup.WithBorder(color), ReplaceCallout);
            Edit(_clouds.Items, (markup) => markup.With(color, markup.Thickness, markup.Opacity), ReplaceCloud);
            Edit(_texts.Items, (markup) => markup.With(markup.Text, markup.FontSize, color), ReplaceText);
            return;
        }

        Color = color;
        NoteToolDefault();
    }

    public void ApplyThickness(double thickness)
    {
        if (!PdfMarkup.IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(markup.Color, thickness, markup.Opacity), Replace);
            Edit(_callouts.Items, (markup) => markup.WithThickness(thickness), ReplaceCallout);
            Edit(_clouds.Items, (markup) => markup.With(markup.Color, thickness, markup.Opacity), ReplaceCloud);
            return;
        }

        Thickness = thickness;
        NoteToolDefault();
    }

    public void ApplyOpacity(double opacity)
    {
        if (!PdfMarkup.IsOpacity(opacity))
        {
            throw new ArgumentOutOfRangeException(nameof(opacity));
        }

        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(markup.Color, markup.Thickness, opacity), Replace);
            Edit(_clouds.Items, (markup) => markup.With(markup.Color, markup.Thickness, opacity), ReplaceCloud);
            return;
        }

        Opacity = opacity;
        NoteToolDefault();
    }

    public void ApplyTextColor(Color color)
    {
        if (HasMarkupSelection)
        {
            Edit(_callouts.Items, (markup) => markup.WithText(color), ReplaceCallout);
            return;
        }

        TextColor = color;
        NoteToolDefault();
    }

    public void ApplyFillColor(Color color)
    {
        if (HasMarkupSelection)
        {
            Edit(_callouts.Items, (markup) => markup.WithFill(color), ReplaceCallout);
            return;
        }

        FillColor = color;
        NoteToolDefault();
    }

    public void ApplyFillOpacity(double fillOpacity)
    {
        if (!PdfMarkup.IsOpacity(fillOpacity))
        {
            throw new ArgumentOutOfRangeException(nameof(fillOpacity));
        }

        if (HasMarkupSelection)
        {
            Edit(_callouts.Items, (markup) => markup.WithFill(fillOpacity), ReplaceCallout);
            return;
        }

        FillOpacity = fillOpacity;
        NoteToolDefault();
    }

    public void ApplyEnds(ArrowEnds ends)
    {
        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(ends, markup.Head, markup.HeadSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
            Edit(_callouts.Items, (markup) => markup.With(ends, markup.Head, markup.HeadSize), ReplaceCallout);
            return;
        }

        Ends = ends;
        NoteToolDefault();
    }

    public void ApplyHead(ArrowHead head)
    {
        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(markup.Ends, head, markup.HeadSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
            Edit(_callouts.Items, (markup) => markup.With(markup.Ends, head, markup.HeadSize), ReplaceCallout);
            return;
        }

        Head = head;
        NoteToolDefault();
    }

    public void ApplyHeadSize(double headSize)
    {
        if (!ArrowEnd.IsSize(headSize))
        {
            throw new ArgumentOutOfRangeException(nameof(headSize));
        }

        if (HasMarkupSelection)
        {
            Edit(_selection.Items, (markup) => markup.With(markup.Ends, markup.Head, headSize), Replace, (markup) => markup.Kind == MarkupKind.Arrow);
            Edit(_callouts.Items, (markup) => markup.With(markup.Ends, markup.Head, headSize), ReplaceCallout);
            return;
        }

        HeadSize = headSize;
        NoteToolDefault();
    }

    public void ApplyFontSize(double fontSize)
    {
        if (!TextMarkup.IsFontSize(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        if (HasMarkupSelection)
        {
            Edit(_texts.Items, (markup) => markup.With(fontSize), ReplaceText);
            Edit(_callouts.Items, (markup) => markup.With(fontSize), ReplaceCallout);
            return;
        }

        FontSize = fontSize;
        NoteToolDefault();
    }

    public void ApplyStyle(TextStyle style)
    {
        if (!style.IsValid)
        {
            throw new ArgumentException("Text style is invalid.", nameof(style));
        }

        if (HasMarkupSelection)
        {
            Edit(_texts.Items, (markup) => markup.With(style), ReplaceText);
            Edit(_callouts.Items, (markup) => markup.With(style), ReplaceCallout);
            return;
        }

        Style = style;
        NoteToolDefault();
    }

    public void ApplyShape(CloudShape shape)
    {
        if (!Enum.IsDefined(shape))
        {
            throw new ArgumentOutOfRangeException(nameof(shape));
        }

        if (HasMarkupSelection)
        {
            Edit(_clouds.Items, (markup) => markup.With(shape), ReplaceCloud);
            return;
        }

        Shape = shape;
        NoteToolDefault();
    }

    internal bool TryRecall(MarkupToolKind kind, out MarkupDefaultValues values)
    {
        return _byTool.TryGetValue(kind, out values);
    }

    internal void Remember(MarkupToolKind kind, MarkupDefaultValues values)
    {
        var stored = values.Style.IsValid ? values : values with { Style = MarkupDefaults.TextStyleFallback() };
        _byTool[kind] = stored;
        ApplyFields(stored);
    }

    internal MarkupDefaultValues Snapshot()
    {
        return new MarkupDefaultValues(Color, Thickness, Opacity, Ends, Head, HeadSize, FontSize, Shape, Style, TextColor, FillColor, FillOpacity);
    }

    internal void ReadPanel(out MarkupToolKind kind, out MarkupDefaultValues values)
    {
        if (_selection.Items.Count > 0)
        {
            var markup = _selection.Items[0];
            kind = ToolOf(markup);
            values = new MarkupDefaultValues(
                markup.Color,
                markup.Thickness,
                markup.Opacity,
                markup.Ends,
                markup.Head,
                markup.HeadSize,
                _fontSize,
                _shape,
                _style);
            return;
        }

        if (_callouts.Items.Count > 0)
        {
            var markup = _callouts.Items[0];
            kind = MarkupToolKind.Callout;
            values = new MarkupDefaultValues(
                markup.Color,
                markup.Thickness,
                _opacity,
                markup.Ends,
                markup.Head,
                markup.HeadSize,
                markup.FontSize,
                _shape,
                markup.Style,
                markup.TextColor,
                markup.FillColor,
                markup.FillOpacity);
            return;
        }

        if (_clouds.Items.Count > 0)
        {
            var markup = _clouds.Items[0];
            kind = MarkupToolKind.Cloud;
            values = new MarkupDefaultValues(
                markup.Color,
                markup.Thickness,
                markup.Opacity,
                _ends,
                _head,
                _headSize,
                _fontSize,
                markup.Shape,
                _style);
            return;
        }

        if (_texts.Items.Count > 0)
        {
            var markup = _texts.Items[0];
            kind = markup.Kind == TextMarkupKind.TextBox ? MarkupToolKind.TextBox : MarkupToolKind.Typewriter;
            values = new MarkupDefaultValues(
                markup.Color,
                _thickness,
                _opacity,
                _ends,
                _head,
                _headSize,
                markup.FontSize,
                _shape,
                markup.Style);
            return;
        }

        if (_stampSelection.Items.Count > 0)
        {
            kind = ToolOf(_stampSelection.Items[0]);
            values = Snapshot();
            return;
        }

        kind = Tool;
        values = Snapshot();
    }

    private void NoteToolDefault()
    {
        if (!MarkupDefaults.Profile(Tool).Any)
        {
            return;
        }

        _byTool[Tool] = Snapshot();
    }

    private void ApplyFields(MarkupDefaultValues values)
    {
        Color = values.Color;
        TextColor = values.TextColor;
        FillColor = values.FillColor;
        FillOpacity = values.FillOpacity;
        Thickness = values.Thickness;
        Opacity = values.Opacity;
        Ends = values.Ends;
        Head = values.Head;
        HeadSize = values.HeadSize;
        FontSize = values.FontSize;
        Style = values.Style.IsValid ? values.Style : MarkupDefaults.TextStyleFallback();
        Shape = values.Shape;
    }

    private static MarkupToolKind ToolOf(PdfMarkup markup)
    {
        return markup.Kind switch
        {
            MarkupKind.Line => MarkupToolKind.Line,
            MarkupKind.Arrow => MarkupToolKind.Arrow,
            MarkupKind.Highlight => MarkupToolKind.Highlight,
            _ => MarkupToolKind.Rectangle,
        };
    }

    private static MarkupToolKind ToolOf(StampMarkup markup)
    {
        if (markup.Pdf is not null)
        {
            return MarkupToolKind.Pdf;
        }

        if (markup.Image is not null)
        {
            return MarkupToolKind.Image;
        }

        return markup.Kind switch
        {
            StampKind.Approved => MarkupToolKind.Approved,
            StampKind.Draft => MarkupToolKind.Draft,
            StampKind.Confidential => MarkupToolKind.Confidential,
            StampKind.Final => MarkupToolKind.Final,
            _ => MarkupToolKind.Image,
        };
    }

    internal void CopyEditorStyle(out double fontSize, out Color color, out TextStyle style)
    {
        if (_editingCallout is CalloutMarkup callout)
        {
            fontSize = callout.FontSize;
            color = callout.TextColor;
            style = callout.Style;
            return;
        }

        fontSize = _fontSize;
        color = _color;
        style = _style;
    }

    public void Apply(MarkupOverlay overlay, HighlightOverlay highlights, int page, double zoom, IReadOnlyList<Rect> glyphs)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(highlights);
        ArgumentNullException.ThrowIfNull(glyphs);
        var strokes = page >= 1 ? _store.ForPage(page) : Array.Empty<PdfMarkup>();
        var text = page >= 1 ? VisibleText(page) : Array.Empty<TextMarkup>();
        var stamps = page >= 1 ? _store.StampsForPage(page) : Array.Empty<StampMarkup>();
        var callouts = page >= 1 ? _store.CalloutsForPage(page) : Array.Empty<CalloutMarkup>();
        var clouds = page >= 1 ? _store.CloudsForPage(page) : Array.Empty<CloudMarkup>();
        PdfMarkup? draft = null;
        TextMarkup? textDraft = null;
        StampMarkup? stampDraft = null;
        CalloutMarkup? calloutDraft = null;
        CloudMarkup? cloudDraft = null;
        var leaderDraft = false;
        if (page >= 1 && _calloutTool && _calloutPhase == CalloutPhase.Elastic)
        {
            calloutDraft = CalloutDraft(page);
        }
        else if (_calloutPhase == CalloutPhase.Leader)
        {
            calloutDraft = LeaderGhost();
            leaderDraft = calloutDraft is not null;
        }
        else if (page >= 1 && _dragging && !_selecting && _gesture == StrokeGesture.None)
        {
            if (_cloudTool)
            {
                cloudDraft = CloudDraft(page);
            }
            else if (_textTool)
            {
                textDraft = _textSession.Draft(_textKind, page, _color, _fontSize, _style);
            }
            else if (_stampTool)
            {
                stampDraft = CaptureStamp(page, commit: false);
            }
            else if (_kind == MarkupKind.Highlight)
            {
                draft = HighlightDraft(page, glyphs);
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
            clouds,
            draft,
            textDraft,
            stampDraft,
            calloutDraft,
            cloudDraft,
            _selection.Items.ToArray(),
            _callouts.Items.ToArray(),
            _clouds.Items.ToArray(),
            _stampSelection.Items.ToArray(),
            TypewriterFrames(),
            _editingCallout,
            leaderDraft,
            zoom);
        highlights.Show(strokes, draft, zoom);
    }

    private bool TryBeginStrokeEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || _calloutTool || _cloudTool || page < 1)
        {
            return false;
        }

        return TryBeginEdit(
            pagePoint,
            page,
            _store.ForPage(page),
            _selection.Items,
            _strokeGesture,
            candidate =>
            {
                if (!MarkupSession.TryHitHandle(candidate, pagePoint, handleSize, out var handle))
                {
                    return false;
                }

                _handle = handle;
                return true;
            },
            markup => markup.HasHandle(_handle),
            (markup, point) => MarkupSession.Hits(markup, point),
            markup => markup.Page,
            VisitStrokePoints,
            static (markup, shift) => markup.With(shift),
            (markup, delta, pageSize) => markup.With(_handle, delta, pageSize));
    }

    private bool TryBeginEdit<T>(
        Point pagePoint,
        int page,
        IReadOnlyList<T> markups,
        IReadOnlyList<T> selected,
        MarkupGesture<T> gesture,
        Func<T, bool> hitHandle,
        Func<T, bool> hasHandle,
        Func<T, Point, bool> hits,
        Func<T, int> pageOf,
        Action<T, Action<Point>> visitPoints,
        Func<T, Vector, T> shift,
        Func<T, Vector, Size, T> resize)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(hitHandle);
        ArgumentNullException.ThrowIfNull(hasHandle);
        ArgumentNullException.ThrowIfNull(hits);
        ArgumentNullException.ThrowIfNull(pageOf);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            var candidate = markups[index];
            if (!selected.Contains(candidate) || !hitHandle(candidate))
            {
                continue;
            }

            var resizing = Matching(selected, page, pageOf, hasHandle);
            if (resizing.Count == 0)
            {
                return false;
            }

            BeginGesture(gesture, resizing, StrokeGesture.PendingResize, visitPoints, shift, resize);
            return true;
        }

        var body = MarkupSelection<T>.Hit(pagePoint, markups, hits);
        if (body is not null && selected.Contains(body))
        {
            var moving = Matching(selected, page, pageOf, _ => true);
            if (moving.Count == 0)
            {
                return false;
            }

            BeginGesture(gesture, moving, StrokeGesture.PendingMove, visitPoints, shift, resize);
            return true;
        }

        return false;
    }

    private void BeginGesture<T>(
        MarkupGesture<T> gesture,
        IReadOnlyList<T> markups,
        StrokeGesture kind,
        Action<T, Action<Point>> visitPoints,
        Func<T, Vector, T> shift,
        Func<T, Vector, Size, T> resize)
        where T : class
    {
        ClearGesture();
        gesture.Begin(markups);
        _gesture = kind;
        _moveGesture = (delta, pageSize) => gesture.Move(delta, pageSize, visitPoints, shift);
        _resizeGesture = (delta, pageSize) => gesture.Update(markup => resize(markup, delta, pageSize));
    }

    private void ApplyMove(Point pagePoint, Size pageSize)
    {
        _moveGesture?.Invoke(pagePoint - _pressPoint, pageSize);
    }

    private void ApplyResize(Point pagePoint, Size pageSize)
    {
        _resizeGesture?.Invoke(pagePoint - _pressPoint, pageSize);
    }

    private void ClearGesture()
    {
        _gesture = StrokeGesture.None;
        _moveGesture = null;
        _resizeGesture = null;
        _strokeGesture.Clear();
        _calloutGesture.Clear();
        _cloudGesture.Clear();
        _stampGesture.Clear();
        _textGesture.Clear();
    }

    private void RestoreGesture()
    {
        _strokeGesture.Restore();
        _calloutGesture.Restore();
        _cloudGesture.Restore();
        _stampGesture.Restore();
        _textGesture.Restore();
        ClearGesture();
    }

    private static List<T> Matching<T>(IReadOnlyList<T> items, int page, Func<T, int> pageOf, Func<T, bool> include)
    {
        var list = new List<T>();
        foreach (var item in items)
        {
            if (pageOf(item) == page && include(item))
            {
                list.Add(item);
            }
        }

        return list;
    }

    private static void VisitStrokePoints(PdfMarkup markup, Action<Point> visit)
    {
        visit(markup.Start);
        visit(markup.End);
    }

    private static void VisitCalloutPoints(CalloutMarkup markup, Action<Point> visit)
    {
        visit(markup.Start);
        visit(markup.End);
    }

    private static void VisitCloudPoints(CloudMarkup markup, Action<Point> visit)
    {
        visit(markup.Start);
        visit(markup.End);
        foreach (var point in markup.Points)
        {
            visit(point);
        }
    }

    private void DropSelection()
    {
        if (_calloutPhase == CalloutPhase.Leader)
        {
            _calloutPhase = CalloutPhase.Tip;
            _leaderTarget = null;
            _calloutSession.Cancel();
        }

        var clearedCallouts = _callouts.Clear();
        var clearedClouds = _clouds.Clear();
        var clearedText = _texts.Clear();
        var clearedStamps = _stampSelection.Clear();
        NoteSelection(_selection.Clear() || clearedCallouts || clearedClouds || clearedText || clearedStamps);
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
        if (_stampPdf is byte[] pdf && _stampDrawing is DrawingImage drawing)
        {
            return commit
                ? _stampSession.Release(pdf, drawing, _stampPageSize, page)
                : _stampSession.Draft(pdf, drawing, _stampPageSize, page);
        }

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
        if (!_calloutSession.IsLive)
        {
            _calloutPhase = CalloutPhase.Tip;
            return;
        }

        if (_calloutPhase == CalloutPhase.Elastic)
        {
            PlaceCallout(page);
            return;
        }

        _arrowTip = _calloutSession.Current;
        _calloutPhase = CalloutPhase.Elastic;
    }

    private void PlaceCallout(int page)
    {
        var box = CalloutLayout.BoxAt(_calloutSession.Current, _calloutSession.PageSize);
        if (!CalloutLayout.HasLength(box, _arrowTip))
        {
            return;
        }

        var created = CreateCallout(page, box, new[] { _arrowTip });
        _store.Add(created);
        _calloutSession.Cancel();
        _calloutPhase = CalloutPhase.Tip;
        SelectCallout(created, extend: false);
        _editingCallout = created;
        _freshCallout = created;
        _pending = CalloutText(created);
    }

    private CalloutMarkup? CalloutDraft(int page)
    {
        if (!_calloutSession.IsLive)
        {
            return null;
        }

        var box = CalloutLayout.BoxAt(_calloutSession.Current, _calloutSession.PageSize);
        return CreateCallout(page, box, new[] { _arrowTip });
    }

    private CalloutMarkup CreateCallout(int page, Rect box, IReadOnlyList<Point> leaders)
    {
        return new CalloutMarkup(
            page,
            box.TopLeft,
            box.BottomRight,
            string.Empty,
            _fontSize,
            _color,
            _textColor,
            _fillColor,
            _fillOpacity,
            _thickness,
            _ends,
            _head,
            _headSize,
            _style,
            leaders);
    }

    private bool TryBeginCalloutEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || _cloudTool || page < 1)
        {
            return false;
        }

        return TryBeginEdit(
            pagePoint,
            page,
            _store.CalloutsForPage(page),
            _callouts.Items,
            _calloutGesture,
            candidate =>
            {
                if (!CalloutLayout.TryHitHandle(candidate, pagePoint, handleSize, out var grip))
                {
                    return false;
                }

                _calloutGrip = grip;
                return true;
            },
            markup => markup.HasGrip(_calloutGrip),
            (markup, point) => CalloutLayout.Hits(markup, point),
            markup => markup.Page,
            VisitCalloutPoints,
            static (markup, shift) => markup.With(shift),
            (markup, delta, pageSize) => markup.With(_calloutGrip, delta, pageSize));
    }

    private void SelectCallout(CalloutMarkup markup, bool extend)
    {
        _callouts.Select(markup, extend);
        if (!extend)
        {
            _selection.Clear();
            _clouds.Clear();
            _texts.Clear();
            _stampSelection.Clear();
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

        if (ReferenceEquals(_freshCallout, current))
        {
            _freshCallout = updated;
        }

        if (ReferenceEquals(_editingCallout, current))
        {
            _editingCallout = updated;
        }

        if (ReferenceEquals(_leaderTarget, current))
        {
            _leaderTarget = updated;
        }

        _calloutGesture.Note(current, updated);
    }

    private void RemoveCallout(CalloutMarkup markup)
    {
        _store.Remove(markup);
        _callouts.Remove(markup);
        if (ReferenceEquals(_freshCallout, markup))
        {
            _freshCallout = null;
        }

        if (ReferenceEquals(_editingCallout, markup))
        {
            _editingCallout = null;
        }

        if (ReferenceEquals(_leaderTarget, markup))
        {
            _leaderTarget = null;
            _calloutPhase = CalloutPhase.Tip;
            _calloutSession.Cancel();
        }

        NoteSelection(true);
    }

    private bool TrackCallout(Point pagePoint, Size pageSize)
    {
        if (!_calloutTool || _calloutPhase != CalloutPhase.Elastic || !_calloutSession.IsLive || _gesture != StrokeGesture.None)
        {
            return false;
        }

        _calloutSession.Move(pagePoint, pageSize);
        return true;
    }

    private bool TrackLeader(Point pagePoint, Size pageSize)
    {
        if (_calloutPhase != CalloutPhase.Leader || !_calloutSession.IsLive || _gesture != StrokeGesture.None)
        {
            return false;
        }

        _calloutSession.Move(pagePoint, pageSize);
        return true;
    }

    private CalloutMarkup? LeaderGhost()
    {
        if (_leaderTarget is not CalloutMarkup target || !_calloutSession.IsLive)
        {
            return null;
        }

        return target.WithLeaders(new[] { _calloutSession.Current });
    }

    private void PlaceAddedLeader()
    {
        var target = _leaderTarget;
        if (target is null)
        {
            _calloutPhase = CalloutPhase.Tip;
            _calloutSession.Cancel();
            return;
        }

        var tip = _calloutSession.Current;
        if (!CalloutLayout.HasLength(new Rect(target.Start, target.End), tip))
        {
            return;
        }

        ReplaceCallout(target, target.WithTip(tip));
        _leaderTarget = null;
        _calloutPhase = CalloutPhase.Tip;
        _calloutSession.Cancel();
    }

    internal void BeginAddLeader(CalloutMarkup markup, Point pagePoint, Size pageSize)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (_calloutPhase == CalloutPhase.Elastic || !_callouts.Items.Contains(markup))
        {
            return;
        }

        _leaderTarget = markup;
        _calloutPhase = CalloutPhase.Leader;
        _calloutSession.Begin(pagePoint, pageSize);
    }

    internal void DeleteLeader(CalloutMarkup markup, int leader)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (markup.Leaders.Count <= 1)
        {
            return;
        }

        var updated = markup.WithoutLeader(leader);
        if (ReferenceEquals(updated, markup))
        {
            return;
        }

        ReplaceCallout(markup, updated);
    }

    internal void FitCallout(CalloutMarkup markup, double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ReplaceCallout(markup, markup.WithBox(CalloutLayout.Fit(markup, pixelsPerDip)));
    }

    internal bool TryCalloutMenu(Point pagePoint, int page, out CalloutMarkup markup, out int leader)
    {
        markup = null!;
        leader = -1;
        if (page < 1 || _calloutPhase is CalloutPhase.Elastic or CalloutPhase.Leader)
        {
            return false;
        }

        foreach (var candidate in _callouts.Items)
        {
            if (candidate.Page != page)
            {
                continue;
            }

            if (CalloutLayout.HitsBox(candidate, pagePoint))
            {
                markup = candidate;
                return true;
            }
        }

        foreach (var candidate in _callouts.Items)
        {
            if (candidate.Page != page)
            {
                continue;
            }

            if (CalloutLayout.TryHitLeader(candidate, pagePoint, out leader))
            {
                markup = candidate;
                return true;
            }
        }

        return false;
    }

    internal bool IsEditingCallout => _editingCallout is not null;

    internal bool IsHighlightDragging => _dragging && Tool == MarkupToolKind.Highlight;

    internal bool IsHighlightCreationDrag => IsHighlightDragging && !_selecting && _gesture == StrokeGesture.None;

    internal bool TryCreationHighlightDrag(Point pagePoint, IReadOnlyList<Rect> glyphs, out bool freeLine)
    {
        freeLine = false;
        ArgumentNullException.ThrowIfNull(glyphs);
        if (!_dragging || Tool != MarkupToolKind.Highlight || _selecting || _gesture != StrokeGesture.None)
        {
            return false;
        }

        if (!_session.TryDrag(out var anchor, out _))
        {
            return false;
        }

        freeLine = !HighlightSnap.TryBounds(glyphs, anchor, pagePoint, out _);
        return true;
    }

    private void ReleaseHighlight(int page, bool extend, IReadOnlyList<Rect> glyphs)
    {
        if (!_session.TryDrag(out var anchor, out var current))
        {
            _session.Cancel();
            SelectAt(_pressPoint, page, extend);
            return;
        }

        if (HighlightSnap.TryFit(glyphs, anchor, current, out var hit, out var bounds))
        {
            _session.Cancel();
            _store.Add(TextHighlight(page, bounds, hit));
            DropSelection();
            return;
        }

        var markup = _session.Release(MarkupKind.Highlight, page, _color, _thickness, _opacity, _ends, _head, _headSize);
        if (markup is not null)
        {
            _store.Add(markup.WithFreeLine(anchor, current));
            DropSelection();
            return;
        }

        if (MarkupSession.Distance(anchor, current) >= MarkupSession.MinimumSize)
        {
            _store.Add(FreeHighlight(page, anchor, current));
            DropSelection();
            return;
        }

        SelectAt(_pressPoint, page, extend);
    }

    private PdfMarkup? HighlightDraft(int page, IReadOnlyList<Rect> glyphs)
    {
        if (!_session.TryDrag(out var anchor, out var current))
        {
            return null;
        }

        if (HighlightSnap.TryFit(glyphs, anchor, current, out var hit, out var bounds))
        {
            return TextHighlight(page, bounds, hit);
        }

        return FreeHighlight(page, anchor, current);
    }

    private PdfMarkup TextHighlight(int page, Rect bounds, IReadOnlyList<Rect> glyphs)
    {
        return new PdfMarkup(
            MarkupKind.Highlight,
            page,
            bounds.TopLeft,
            bounds.BottomRight,
            _color,
            _thickness,
            _opacity,
            _ends,
            _head,
            _headSize,
            glyphs,
            false,
            bounds.TopLeft,
            bounds.BottomRight);
    }

    private PdfMarkup FreeHighlight(int page, Point anchor, Point current)
    {
        var start = new Point(Math.Min(anchor.X, current.X), Math.Min(anchor.Y, current.Y));
        var end = new Point(Math.Max(anchor.X, current.X), Math.Max(anchor.Y, current.Y));
        if (end.X - start.X < MarkupSession.MinimumSize)
        {
            var mid = (start.X + end.X) / 2;
            start = new Point(mid - (MarkupSession.MinimumSize / 2), start.Y);
            end = new Point(mid + (MarkupSession.MinimumSize / 2), end.Y);
        }

        if (end.Y - start.Y < MarkupSession.MinimumSize)
        {
            var mid = (start.Y + end.Y) / 2;
            start = new Point(start.X, mid - (MarkupSession.MinimumSize / 2));
            end = new Point(end.X, mid + (MarkupSession.MinimumSize / 2));
        }

        return new PdfMarkup(
            MarkupKind.Highlight,
            page,
            start,
            end,
            _color,
            _thickness,
            _opacity,
            _ends,
            _head,
            _headSize,
            Array.Empty<Rect>(),
            true,
            anchor,
            current);
    }

    private void ReleaseCloud(int page, bool extend)
    {
        if (_cloudFreeform)
        {
            if (_cloudSession.Release(out var points))
            {
                _store.Add(CloudMarkup.Freeform(page, points, _color, _thickness, _opacity));
                DropSelection();
                return;
            }
        }
        else
        {
            var box = _session.Release(MarkupKind.Rectangle, page, _color, _thickness, _opacity, _ends, _head, _headSize);
            if (box is not null)
            {
                _store.Add(CloudMarkup.Rectangular(page, box.Start, box.End, _color, _thickness, _opacity));
                DropSelection();
                return;
            }
        }

        SelectAt(_pressPoint, page, extend);
    }

    private CloudMarkup? CloudDraft(int page)
    {
        if (_cloudFreeform)
        {
            return _cloudSession.TryPoints(out var points)
                ? CloudMarkup.Freeform(page, points, _color, _thickness, _opacity)
                : null;
        }

        var box = _session.Draft(MarkupKind.Rectangle, page, _color, _thickness, _opacity, _ends, _head, _headSize);
        return box is null ? null : CloudMarkup.Rectangular(page, box.Start, box.End, _color, _thickness, _opacity);
    }

    private bool TryBeginCloudEdit(Point pagePoint, int page, double handleSize)
    {
        if (_textTool || _stampTool || _calloutTool || page < 1)
        {
            return false;
        }

        return TryBeginEdit(
            pagePoint,
            page,
            _store.CloudsForPage(page),
            _clouds.Items,
            _cloudGesture,
            candidate =>
            {
                if (!CloudLayout.TryHitHandle(candidate, pagePoint, handleSize, out var handle))
                {
                    return false;
                }

                _handle = handle;
                return true;
            },
            markup => markup.HasHandle(_handle),
            (markup, point) => CloudLayout.Hits(markup, point),
            markup => markup.Page,
            VisitCloudPoints,
            static (markup, shift) => markup.With(shift),
            (markup, delta, pageSize) => markup.With(_handle, delta, pageSize));
    }

    private void SelectCloud(CloudMarkup markup, bool extend)
    {
        _clouds.Select(markup, extend);
        if (!extend)
        {
            _selection.Clear();
            _callouts.Clear();
            _texts.Clear();
            _stampSelection.Clear();
        }

        NoteSelection(true);
    }

    private void SelectText(TextMarkup markup, bool extend)
    {
        _texts.Select(markup, extend);
        if (!extend)
        {
            _selection.Clear();
            _callouts.Clear();
            _clouds.Clear();
            _stampSelection.Clear();
        }

        NoteSelection(true);
    }

    private bool TryBeginStampEdit(Point pagePoint, int page, double handleSize)
    {
        if (_active || page < 1)
        {
            return false;
        }

        return TryBeginEdit(
            pagePoint,
            page,
            _store.StampsForPage(page),
            _stampSelection.Items,
            _stampGesture,
            candidate =>
            {
                if (!MarkupSession.TryHitHandle(StampMarkupLayout.BoundsMarkup(candidate), pagePoint, handleSize, out var handle))
                {
                    return false;
                }

                _handle = handle;
                return true;
            },
            _ => MarkupHandles.IsBoxHandle(_handle),
            (markup, point) => StampMarkupLayout.Hits(markup, point),
            markup => markup.Page,
            VisitStampPoints,
            static (markup, shift) => markup.With(shift),
            (markup, delta, pageSize) => markup.With(_handle, delta, pageSize));
    }

    private void SelectStamp(StampMarkup markup, bool extend)
    {
        _stampSelection.Select(markup, extend);
        if (!extend)
        {
            _selection.Clear();
            _callouts.Clear();
            _clouds.Clear();
            _texts.Clear();
        }

        NoteSelection(true);
    }

    private void ReplaceStamp(StampMarkup current, StampMarkup updated)
    {
        _store.Replace(current, updated);
        _stampSelection.Replace(current, updated);
        _stampGesture.Note(current, updated);
    }

    private static void VisitStampPoints(StampMarkup markup, Action<Point> visit)
    {
        var bounds = StampMarkupLayout.Bounds(markup);
        visit(bounds.TopLeft);
        visit(bounds.TopRight);
        visit(bounds.BottomRight);
        visit(bounds.BottomLeft);
    }

    private void ReplaceText(TextMarkup current, TextMarkup updated)
    {
        _store.Replace(current, updated);
        _texts.Replace(current, updated);
        _textGesture.Note(current, updated);
        if (ReferenceEquals(_editing, current))
        {
            _editing = updated;
        }
    }

    private bool TryBeginTypewriterMove(Point pagePoint, int page)
    {
        if (page < 1 || (_active && Tool != MarkupToolKind.Typewriter))
        {
            return false;
        }

        return TryBeginEdit(
            pagePoint,
            page,
            _store.TextForPage(page),
            _texts.Items,
            _textGesture,
            static _ => false,
            static _ => false,
            static (markup, point) => markup.Kind == TextMarkupKind.Typewriter && TextMarkupLayout.Hits(markup, point),
            static markup => markup.Page,
            static (markup, visit) =>
            {
                visit(markup.Start);
                visit(markup.End);
            },
            static (markup, shift) => markup.With(shift),
            static (markup, _, _) => markup);
    }

    private void NoteTypewriterEdit(int page)
    {
        if (HitTypewriter(_pressPoint, page) is TextMarkup markup && _texts.Items.Contains(markup))
        {
            _typewriterEdit = markup;
        }
    }

    private TextMarkup? HitTypewriter(Point pagePoint, int page)
    {
        if (page < 1)
        {
            return null;
        }

        var markups = _store.TextForPage(page);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            var markup = markups[index];
            if (markup.Kind == TextMarkupKind.Typewriter && TextMarkupLayout.Hits(markup, pagePoint))
            {
                return markup;
            }
        }

        return null;
    }

    private IReadOnlyList<TextMarkup> TypewriterFrames()
    {
        if (_texts.Items.Count == 0)
        {
            return Array.Empty<TextMarkup>();
        }

        var frames = new List<TextMarkup>();
        foreach (var markup in _texts.Items)
        {
            if (markup.Kind == TextMarkupKind.Typewriter && !ReferenceEquals(markup, _editing))
            {
                frames.Add(markup);
            }
        }

        return frames;
    }

    private void ReplaceCloud(CloudMarkup current, CloudMarkup updated)
    {
        _store.Replace(current, updated);
        _clouds.Replace(current, updated);
        _cloudGesture.Note(current, updated);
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
            markup.Color,
            markup.Style);
    }
}
