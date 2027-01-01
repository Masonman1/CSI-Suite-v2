using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using Common.UI;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.Surface;

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern property bar owner.")]
internal sealed class SurfacePropertyBar
{
    private readonly SurfacePropertyCommit _commit;
    private readonly SurfacePropertyView _view;
    private readonly Func<Func<Task>, Task> _persist;
    private readonly Func<PageSurface?> _page;
    private readonly Func<SurfaceToolDefaults?> _active;
    private readonly Action<string> _report;
    private readonly ToolSwitch _tools;
    private readonly DocumentPaneLayout _layout;
    private readonly TextBoxPropertyBar _textBoxBar;
    private readonly TypewriterPropertyBar _typewriterBar;
    private readonly ShapePropertyBar _shapeBar;
    private readonly RectCloudPropertyBar _rectCloudBar;
    private readonly CalloutPropertyBar _calloutBar;
    private readonly HighlightPropertyBar _highlightBar;
    private readonly StrikePropertyBar _strikeBar;
    private readonly List<DocumentPane> _panes = [];
    private SurfaceToolDefaults? _shownTool;
    private IMarkup? _shownSelection;
    private DocumentPane? _shownPane;
    private DocumentSession? _shownSession;
    private bool _shown;
    private bool _refreshing;

    [SuppressMessage("NDepend", "ND1004:AvoidMethodsWithTooManyParameters", Justification = "distinct injected property bars, commit, view, and callbacks.")]
    public SurfacePropertyBar(
        TextBoxPropertyBar textBoxBar,
        TypewriterPropertyBar typewriterBar,
        ShapePropertyBar shapeBar,
        RectCloudPropertyBar rectCloudBar,
        CalloutPropertyBar calloutBar,
        HighlightPropertyBar highlightBar,
        StrikePropertyBar strikeBar,
        SurfacePropertyCommit commit,
        SurfacePropertyView view,
        Func<Func<Task>, Task> persist,
        Func<PageSurface?> page,
        Func<SurfaceToolDefaults?> active,
        Action<string> report,
        ToolSwitch tools,
        DocumentPaneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(textBoxBar);
        ArgumentNullException.ThrowIfNull(typewriterBar);
        ArgumentNullException.ThrowIfNull(shapeBar);
        ArgumentNullException.ThrowIfNull(rectCloudBar);
        ArgumentNullException.ThrowIfNull(calloutBar);
        ArgumentNullException.ThrowIfNull(highlightBar);
        ArgumentNullException.ThrowIfNull(strikeBar);
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(persist);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(layout);
        _commit = commit;
        _view = view;
        _persist = persist;
        _page = page;
        _active = active;
        _report = report;
        _tools = tools;
        _layout = layout;
        _textBoxBar = textBoxBar;
        _typewriterBar = typewriterBar;
        _shapeBar = shapeBar;
        _rectCloudBar = rectCloudBar;
        _calloutBar = calloutBar;
        _highlightBar = highlightBar;
        _strikeBar = strikeBar;
        _textBoxBar.Attach(
            OnTextColor,
            () => Observe(OnTextBoxFontSize()),
            () => Observe(OnTextBoxBold()),
            () => Observe(OnTextBoxItalic()),
            () => Observe(OnTextBoxUnderline()),
            horizontal => Observe(OnTextBoxAlign(horizontal)),
            () => Observe(OnTextBoxVerticalAlignment()),
            OnTextBoxBorderColor,
            () => Observe(OnTextBoxBorderThickness()),
            OnTextBoxFillColor,
            () => Observe(OnTextBoxFillOpacity()));
        _typewriterBar.Attach(
            OnTypewriterTextColor,
            () => Observe(OnTypewriterFontSize()),
            () => Observe(OnTypewriterBold()),
            () => Observe(OnTypewriterItalic()),
            () => Observe(OnTypewriterUnderline()),
            horizontal => Observe(OnTypewriterAlign(horizontal)));
        _shapeBar.Attach(OnShapeColor, () => Observe(OnShapeThickness()), () => Observe(OnShapeArrowSize()));
        _rectCloudBar.Attach(
            OnRectCloudColor,
            () => Observe(OnRectCloudThickness()),
            OnRectCloudFillColor,
            () => Observe(OnRectCloudFillOpacity()),
            () => Observe(OnRectCloudScallop()),
            () => Observe(OnRectCloudInvert()),
            () => Observe(OnRectCloudRectangle()));
        _highlightBar.Attach(OnHighlightColor, () => Observe(OnHighlightOpacity()));
        _strikeBar.Attach(OnStrikeColor, () => Observe(OnStrikeThickness()));
        _calloutBar.Attach(
            OnCalloutTextColor,
            () => Observe(OnCalloutFontSize()),
            () => Observe(OnCalloutBold()),
            () => Observe(OnCalloutItalic()),
            () => Observe(OnCalloutUnderline()),
            horizontal => Observe(OnCalloutAlign(horizontal)),
            () => Observe(OnCalloutVerticalAlignment()),
            OnCalloutBorderColor,
            () => Observe(OnCalloutBorderThickness()),
            OnCalloutFillColor,
            () => Observe(OnCalloutFillOpacity()));
    }

    internal void Subscribe()
    {
        _tools.Switched += OnSwitched;
        _tools.ExitedToIdle += OnFinishedTool;
        _tools.Applied += OnFinishedTool;
        _layout.PaneOpened += SubscribePane;
        _layout.PaneClosed += UnsubscribePane;
        _layout.FocusChanged += OnPaneFocusChanged;
        _layout.PageChanged += OnLayoutChanged;
        _layout.SplitChanged += OnPaneFocusChanged;
    }

    internal void Unsubscribe()
    {
        _tools.Switched -= OnSwitched;
        _tools.ExitedToIdle -= OnFinishedTool;
        _tools.Applied -= OnFinishedTool;
        _layout.PaneOpened -= SubscribePane;
        _layout.PaneClosed -= UnsubscribePane;
        _layout.FocusChanged -= OnPaneFocusChanged;
        _layout.PageChanged -= OnLayoutChanged;
        _layout.SplitChanged -= OnPaneFocusChanged;
        foreach (var pane in _panes.ToArray())
        {
            UnsubscribePane(pane);
        }
    }

    [SuppressMessage("NDepend", "ND1003:AvoidMethodsTooBigTooComplex", Justification = "single-concern method that shows the active tool's property bar.")]
    public void Show(SurfaceToolDefaults? active)
    {
        if (AlreadyDisplays(active))
        {
            Remember(active);
            return;
        }

        _textBoxBar.Visibility = Visibility.Collapsed;
        _typewriterBar.Visibility = Visibility.Collapsed;
        _shapeBar.Visibility = Visibility.Collapsed;
        _rectCloudBar.Visibility = Visibility.Collapsed;
        _calloutBar.Visibility = Visibility.Collapsed;
        _highlightBar.Visibility = Visibility.Collapsed;
        _strikeBar.Visibility = Visibility.Collapsed;
        _refreshing = true;
        try
        {
            if (_view.ShowsTextBoxBar(_page(), active)
                && _view.TryViewText(_page(), active, out var textBoxSize, out var textBoxColor))
            {
                _textBoxBar.ShowTextColor(textBoxColor);
                if (_view.TryViewTextBorder(_page(), active, out var textBoxBorder))
                {
                    _textBoxBar.ShowBorderColor(textBoxBorder);
                }

                _textBoxBar.ShowFontSize(textBoxSize);
                if (_view.TryViewTextStyle(_page(), active, out _, out _, out _, out _, out var textBoxVertical))
                {
                    _textBoxBar.ShowVertical(textBoxVertical);
                }

                if (_view.TryViewFill(_page(), active, out var textBoxFill, out var textBoxFillOpacity))
                {
                    _textBoxBar.ShowFill(textBoxFill, textBoxFillOpacity);
                }

                if (_view.TryViewBorderThickness(_page(), active, out var textBoxThickness))
                {
                    _textBoxBar.ShowBorderThickness(textBoxThickness);
                }

                _textBoxBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsTypewriterBar(_page(), active)
                && _view.TryViewText(_page(), active, out var typewriterSize, out var typewriterColor))
            {
                _typewriterBar.Show(typewriterSize, typewriterColor);
                _typewriterBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsCalloutBar(_page(), active)
                && _view.TryViewCallout(_page(), active, out var calloutSize, out var callout))
            {
                _calloutBar.ShowTextColor(callout.Text);
                _calloutBar.ShowBorderColor(callout.Border);
                _calloutBar.ShowFill(callout.Fill, callout.FillOpacity);
                _calloutBar.ShowFontSize(calloutSize);
                _calloutBar.ShowBorderThickness(callout.Thickness);
                if (_view.TryViewTextStyle(_page(), active, out _, out _, out _, out _, out var calloutVertical))
                {
                    _calloutBar.ShowVertical(calloutVertical);
                }

                _calloutBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsHighlightBar(_page(), active)
                && _view.TryViewHighlight(_page(), active, out var highlightColor, out var highlightOpacity))
            {
                _highlightBar.Show(highlightColor, SurfaceHighlightDefaults.Percent(highlightOpacity));
                _highlightBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsStrikeBar(_page(), active)
                && _view.TryViewStroke(_page(), active, out var strikeColor, out var strikeThickness))
            {
                _strikeBar.Show(strikeColor, strikeThickness);
                _strikeBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsRectCloudBar(_page(), active)
                && _view.TryViewStroke(_page(), active, out var rectColor, out var rectThickness))
            {
                _rectCloudBar.ShowStroke(rectColor, rectThickness);
                if (_view.TryViewFill(_page(), active, out var rectFill, out var rectFillOpacity))
                {
                    _rectCloudBar.ShowFill(rectFill, rectFillOpacity);
                }

                var showScallop = _view.TryViewScallop(_page(), active, out var scallop);
                _rectCloudBar.ShowScallop(showScallop, scallop);
                var showRectangle = _view.TryViewCloudRectangle(active, out var rectangle);
                _rectCloudBar.ShowRectangle(showRectangle, rectangle);
                _rectCloudBar.Visibility = Visibility.Visible;
                return;
            }

            if (_view.ShowsShapeBar(_page(), active)
                && _view.TryViewStroke(_page(), active, out var shapeColor, out var shapeThickness))
            {
                var showArrowSize = _view.TryViewArrowSize(_page(), active, out var arrowSize);
                _shapeBar.Show(shapeColor, shapeThickness, showArrowSize, arrowSize);
                _shapeBar.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            Remember(active);
            _refreshing = false;
        }
    }

    private bool AlreadyDisplays(SurfaceToolDefaults? active)
    {
        if (!_shown)
        {
            return false;
        }

        var page = _page();
        if (_view.ShowsTextBoxBar(page, active)
            && _view.TryViewText(page, active, out var textBoxSize, out var textBoxColor))
        {
            return OnlyVisible(_textBoxBar) && DisplaysTextBox(page, active, textBoxSize, textBoxColor);
        }

        if (_view.ShowsTypewriterBar(page, active)
            && _view.TryViewText(page, active, out var typewriterSize, out var typewriterColor))
        {
            return OnlyVisible(_typewriterBar) && _typewriterBar.Displays(typewriterSize, typewriterColor);
        }

        if (_view.ShowsCalloutBar(page, active)
            && _view.TryViewCallout(page, active, out var calloutSize, out var callout))
        {
            return OnlyVisible(_calloutBar) && DisplaysCallout(page, active, calloutSize, callout);
        }

        if (_view.ShowsHighlightBar(page, active)
            && _view.TryViewHighlight(page, active, out var highlightColor, out var highlightOpacity))
        {
            return OnlyVisible(_highlightBar)
                && _highlightBar.Displays(highlightColor, SurfaceHighlightDefaults.Percent(highlightOpacity));
        }

        if (_view.ShowsStrikeBar(page, active)
            && _view.TryViewStroke(page, active, out var strikeColor, out var strikeThickness))
        {
            return OnlyVisible(_strikeBar) && _strikeBar.Displays(strikeColor, strikeThickness);
        }

        if (_view.ShowsRectCloudBar(page, active)
            && _view.TryViewStroke(page, active, out var rectColor, out var rectThickness))
        {
            return OnlyVisible(_rectCloudBar) && DisplaysRectCloud(page, active, rectColor, rectThickness);
        }

        if (_view.ShowsShapeBar(page, active)
            && _view.TryViewStroke(page, active, out var shapeColor, out var shapeThickness))
        {
            var showArrowSize = _view.TryViewArrowSize(page, active, out var arrowSize);
            return OnlyVisible(_shapeBar) && _shapeBar.Displays(shapeColor, shapeThickness, showArrowSize, arrowSize);
        }

        return NoneVisible();
    }

    private bool DisplaysTextBox(PageSurface? page, SurfaceToolDefaults? active, double fontSize, Color color)
    {
        if (!_textBoxBar.DisplaysTextColor(color) || !_textBoxBar.DisplaysFontSize(fontSize))
        {
            return false;
        }

        if (_view.TryViewTextBorder(page, active, out var border) && !_textBoxBar.DisplaysBorderColor(border))
        {
            return false;
        }

        if (_view.TryViewTextStyle(page, active, out _, out _, out _, out _, out var vertical)
            && !_textBoxBar.DisplaysVertical(vertical))
        {
            return false;
        }

        if (_view.TryViewFill(page, active, out var fill, out var fillOpacity) && !_textBoxBar.DisplaysFill(fill, fillOpacity))
        {
            return false;
        }

        return !_view.TryViewBorderThickness(page, active, out var thickness) || _textBoxBar.DisplaysBorderThickness(thickness);
    }

    private bool DisplaysCallout(PageSurface? page, SurfaceToolDefaults? active, double fontSize, SurfaceCallout callout)
    {
        if (!_calloutBar.DisplaysTextColor(callout.Text)
            || !_calloutBar.DisplaysBorderColor(callout.Border)
            || !_calloutBar.DisplaysFill(callout.Fill, callout.FillOpacity)
            || !_calloutBar.DisplaysFontSize(fontSize)
            || !_calloutBar.DisplaysBorderThickness(callout.Thickness))
        {
            return false;
        }

        return !_view.TryViewTextStyle(page, active, out _, out _, out _, out _, out var vertical)
            || _calloutBar.DisplaysVertical(vertical);
    }

    private bool DisplaysRectCloud(PageSurface? page, SurfaceToolDefaults? active, Color color, double thickness)
    {
        if (!_rectCloudBar.DisplaysStroke(color, thickness))
        {
            return false;
        }

        if (_view.TryViewFill(page, active, out var fill, out var fillOpacity) && !_rectCloudBar.DisplaysFill(fill, fillOpacity))
        {
            return false;
        }

        var showScallop = _view.TryViewScallop(page, active, out var scallop);
        if (!_rectCloudBar.DisplaysScallop(showScallop, scallop))
        {
            return false;
        }

        var showRectangle = _view.TryViewCloudRectangle(active, out var rectangle);
        return _rectCloudBar.DisplaysRectangle(showRectangle, rectangle);
    }

    private bool OnlyVisible(FrameworkElement bar)
    {
        return bar.Visibility == Visibility.Visible
            && OtherBarsCollapsed(bar);
    }

    private bool OtherBarsCollapsed(FrameworkElement shown)
    {
        return CollapsedUnless(_textBoxBar, shown)
            && CollapsedUnless(_typewriterBar, shown)
            && CollapsedUnless(_shapeBar, shown)
            && CollapsedUnless(_rectCloudBar, shown)
            && CollapsedUnless(_calloutBar, shown)
            && CollapsedUnless(_highlightBar, shown)
            && CollapsedUnless(_strikeBar, shown);
    }

    private bool NoneVisible()
    {
        return OtherBarsCollapsed(_textBoxBar) && _textBoxBar.Visibility == Visibility.Collapsed;
    }

    private static bool CollapsedUnless(FrameworkElement bar, FrameworkElement shown)
    {
        return ReferenceEquals(bar, shown) || bar.Visibility == Visibility.Collapsed;
    }

    private void Remember(SurfaceToolDefaults? active)
    {
        _shownTool = active;
        _shownSelection = _page()?.Selected;
        _shownPane = FocusedPane();
        _shownSession = _layout.FocusSession;
        _shown = true;
    }

    private void OnSwitched(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Show(snapshot.Active);
        _report(string.Empty);
    }

    private void OnFinishedTool(ToolSwitchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Show(snapshot.Active);
    }

    private void OnLayoutChanged(object? sender, EventArgs e)
    {
        var active = _active();
        if (_shown
            && ReferenceEquals(active, _shownTool)
            && ReferenceEquals(_page()?.Selected, _shownSelection))
        {
            return;
        }

        Show(active);
    }

    private void OnPaneFocusChanged(object? sender, EventArgs e)
    {
        var active = _active();
        var pane = FocusedPane();
        var session = _layout.FocusSession;
        if (_shown
            && ReferenceEquals(active, _shownTool)
            && ReferenceEquals(_page()?.Selected, _shownSelection)
            && (!ReferenceEquals(pane, _shownPane) || ReferenceEquals(session, _shownSession)))
        {
            _shownPane = pane;
            _shownSession = session;
            return;
        }

        Show(active);
    }

    private DocumentPane? FocusedPane()
    {
        foreach (var pane in _panes)
        {
            if (_layout.IsFocus(pane))
            {
                return pane;
            }
        }

        return null;
    }

    private void SubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (_panes.Contains(pane))
        {
            return;
        }

        pane.SelectionChanged += OnSelectionChanged;
        _panes.Add(pane);
    }

    private void UnsubscribePane(DocumentPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.SelectionChanged -= OnSelectionChanged;
        _panes.Remove(pane);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        OnLayoutChanged(sender, e);
    }

    private void OnHighlightColor()
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out var color, out _))
        {
            return;
        }

        _highlightBar.OpenColor(color, chosen => Observe(CommitHighlightColor(chosen)));
    }

    private async Task CommitHighlightColor(Color chosen)
    {
        await CommitPersist(() => _commit.HighlightAsync(_page(), _active(), chosen));
    }

    private void OnShapeColor()
    {
        OpenStrokeColor(_shapeBar.OpenColor);
    }

    private void OnRectCloudColor()
    {
        OpenStrokeColor(_rectCloudBar.OpenColor);
    }

    private void OnStrikeColor()
    {
        OpenStrokeColor(_strikeBar.OpenColor);
    }

    private void OpenStrokeColor(Action<Color, Action<Color>> open)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
        {
            return;
        }

        open(color, chosen => Observe(CommitStrokeColor(chosen, thickness)));
    }

    private async Task CommitStrokeColor(Color chosen, double thickness)
    {
        await CommitPersist(() => _commit.StrokeAsync(_page(), _active(), chosen, thickness));
    }

    private void OnTextColor()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        _textBoxBar.OpenTextColor(color, chosen => Observe(CommitTextColor(fontSize, chosen)));
    }

    private void OnTextBoxBorderColor()
    {
        if (_refreshing || !_view.TryViewTextBorder(_page(), _active(), out var border))
        {
            return;
        }

        _textBoxBar.OpenBorderColor(border, chosen => Observe(CommitTextBoxBorderColor(chosen)));
    }

    private async Task CommitTextBoxBorderColor(Color chosen)
    {
        await CommitPersist(() => _commit.TextBorderAsync(_page(), _active(), chosen));
    }

    private void OnTypewriterTextColor()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        _typewriterBar.OpenColor(color, chosen => Observe(CommitTextColor(fontSize, chosen)));
    }

    private void OnCalloutBorderColor()
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        _calloutBar.OpenBorderColor(callout.Border, chosen => Observe(CommitCalloutBorderColor(callout, chosen)));
    }

    private async Task CommitCalloutBorderColor(SurfaceCallout callout, Color chosen)
    {
        await CommitPersist(() => _commit.CalloutAsync(_page(), _active(), callout.WithBorder(chosen)));
    }

    private void OnCalloutTextColor()
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        _calloutBar.OpenTextColor(callout.Text, chosen => Observe(CommitCalloutTextColor(callout, chosen)));
    }

    private async Task CommitCalloutTextColor(SurfaceCallout callout, Color chosen)
    {
        await CommitPersist(() => _commit.CalloutAsync(_page(), _active(), callout.WithText(chosen)));
    }

    private void OnCalloutFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _calloutBar.OpenFillColor(fill, chosen => Observe(CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity))));
    }

    private void OnRectCloudFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _rectCloudBar.OpenFillColor(fill, chosen => Observe(CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity))));
    }

    private void OnTextBoxFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _textBoxBar.OpenFillColor(fill, chosen => Observe(CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity))));
    }

    private Task OnCalloutFillOpacity()
    {
        return CommitFillOpacity(_calloutBar.FillOpacityText);
    }

    private Task OnRectCloudFillOpacity()
    {
        return CommitFillOpacity(_rectCloudBar.FillOpacityText);
    }

    private Task OnTextBoxFillOpacity()
    {
        return CommitFillOpacity(_textBoxBar.FillOpacityText);
    }

    private async Task CommitFillOpacity(string text)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(text, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            Show(_active());
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await CommitPersist(() => _commit.FillAsync(_page(), _active(), fill, entered));
    }

    private async Task OnRectCloudScallop()
    {
        if (_refreshing || !_view.TryViewScallop(_page(), _active(), out var scallop))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_rectCloudBar.ScallopText, out var entered) || !SurfaceStroke.IsScallop(entered))
        {
            Show(_active());
            return;
        }

        if (entered == scallop)
        {
            return;
        }

        await CommitPersist(() => _commit.ScallopAsync(_page(), _active(), entered));
    }

    private async Task OnShapeArrowSize()
    {
        if (_refreshing || !_view.TryViewArrowSize(_page(), _active(), out var arrowSize))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_shapeBar.ArrowSizeText, out var entered) || !SurfaceStroke.IsArrowSize(entered))
        {
            Show(_active());
            return;
        }

        if (entered == arrowSize)
        {
            return;
        }

        await CommitPersist(() => _commit.ArrowSizeAsync(_page(), _active(), entered));
    }

    private async Task OnRectCloudInvert()
    {
        if (_refreshing || !_view.TryViewInvert(_page(), _active(), out var invert))
        {
            return;
        }

        await CommitPersist(() => _commit.InvertAsync(_page(), _active(), !invert));
    }

    private Task OnRectCloudRectangle()
    {
        if (_refreshing || !_view.TryViewCloudRectangle(_active(), out var rectangle))
        {
            return Task.CompletedTask;
        }

        return CommitPersist(() => _commit.RectangleAsync(_active(), !rectangle));
    }

    private async Task OnCalloutBorderThickness()
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBar.BorderThicknessText, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show(_active());
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await CommitPersist(() => _commit.BorderThicknessAsync(_page(), _active(), entered));
    }

    private async Task OnTextBoxBorderThickness()
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_textBoxBar.BorderThicknessText, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show(_active());
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await CommitPersist(() => _commit.BorderThicknessAsync(_page(), _active(), entered));
    }

    private async Task OnHighlightOpacity()
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out _, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_highlightBar.OpacityText, out var entered) || !SurfaceHighlightDefaults.IsPercent(entered))
        {
            Show(_active());
            return;
        }

        var next = SurfaceHighlightDefaults.FromPercent(entered);
        if (next == opacity)
        {
            return;
        }

        await CommitPersist(() => _commit.HighlightOpacityAsync(_page(), _active(), next));
    }

    private async Task OnCalloutFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show(_active());
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await CommitPersist(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private async Task OnTextBoxFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_textBoxBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show(_active());
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await CommitPersist(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private async Task OnTypewriterFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_typewriterBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show(_active());
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await CommitPersist(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private Task OnShapeThickness()
    {
        return CommitStrokeThickness(_shapeBar.ThicknessText);
    }

    private Task OnRectCloudThickness()
    {
        return CommitStrokeThickness(_rectCloudBar.ThicknessText);
    }

    private Task OnStrikeThickness()
    {
        return CommitStrokeThickness(_strikeBar.ThicknessText);
    }

    private async Task CommitStrokeThickness(string text)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(text, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show(_active());
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await CommitPersist(() => _commit.StrokeAsync(_page(), _active(), color, entered));
    }

    private async Task OnTextBoxBold()
    {
        await CommitTextStyleAsync(true, false, false, null, _textBoxBar.TryReadVertical);
    }

    private async Task OnTextBoxItalic()
    {
        await CommitTextStyleAsync(false, true, false, null, _textBoxBar.TryReadVertical);
    }

    private async Task OnTextBoxUnderline()
    {
        await CommitTextStyleAsync(false, false, true, null, _textBoxBar.TryReadVertical);
    }

    private async Task OnTextBoxAlign(HorizontalAlignment? horizontal)
    {
        await CommitTextStyleAsync(false, false, false, horizontal, _textBoxBar.TryReadVertical);
    }

    private async Task OnTextBoxVerticalAlignment()
    {
        await CommitTextStyleAsync(false, false, false, null, _textBoxBar.TryReadVertical);
    }

    private async Task OnCalloutBold()
    {
        await CommitTextStyleAsync(true, false, false, null, _calloutBar.TryReadVertical);
    }

    private async Task OnCalloutItalic()
    {
        await CommitTextStyleAsync(false, true, false, null, _calloutBar.TryReadVertical);
    }

    private async Task OnCalloutUnderline()
    {
        await CommitTextStyleAsync(false, false, true, null, _calloutBar.TryReadVertical);
    }

    private async Task OnCalloutAlign(HorizontalAlignment? horizontal)
    {
        await CommitTextStyleAsync(false, false, false, horizontal, _calloutBar.TryReadVertical);
    }

    private async Task OnCalloutVerticalAlignment()
    {
        await CommitTextStyleAsync(false, false, false, null, _calloutBar.TryReadVertical);
    }

    private async Task CommitTextStyleAsync(
        bool toggleBold,
        bool toggleItalic,
        bool toggleUnderline,
        HorizontalAlignment? horizontal,
        TryReadVerticalAlignment? tryReadVertical)
    {
        if (_refreshing || !_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var currentHorizontal, out var vertical))
        {
            return;
        }

        var nextBold = toggleBold ? !bold : bold;
        var nextItalic = toggleItalic ? !italic : italic;
        var nextUnderline = toggleUnderline ? !underline : underline;
        var nextHorizontal = horizontal ?? currentHorizontal;
        var nextVertical = tryReadVertical is not null && tryReadVertical(out var readVertical)
            ? readVertical
            : vertical;
        if (nextBold == bold
            && nextItalic == italic
            && nextUnderline == underline
            && nextHorizontal == currentHorizontal
            && nextVertical == vertical)
        {
            return;
        }

        await CommitPersist(() => _commit.TextStyleAsync(
            _page(),
            _active(),
            nextBold,
            nextItalic,
            nextUnderline,
            nextHorizontal,
            nextVertical));
    }

    private async Task CommitTextColor(double fontSize, Color chosen)
    {
        await CommitPersist(() => _commit.TextAsync(_page(), _active(), fontSize, chosen));
    }

    private async Task CommitTextBoxFill(Color chosen, double opacity)
    {
        await CommitPersist(() => _commit.FillAsync(_page(), _active(), chosen, opacity));
    }

    private static double ShownFillOpacity(Color chosen, double opacity)
    {
        if (chosen.A == 0 || opacity > 0)
        {
            return opacity;
        }

        return SurfaceCallout.MaximumOpacity;
    }

    private async Task OnTypewriterBold()
    {
        await CommitTextStyleAsync(toggleBold: true, toggleItalic: false, toggleUnderline: false, horizontal: null, tryReadVertical: null);
    }

    private async Task OnTypewriterItalic()
    {
        await CommitTextStyleAsync(toggleBold: false, toggleItalic: true, toggleUnderline: false, horizontal: null, tryReadVertical: null);
    }

    private async Task OnTypewriterUnderline()
    {
        await CommitTextStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: true, horizontal: null, tryReadVertical: null);
    }

    private async Task OnTypewriterAlign(HorizontalAlignment? horizontal)
    {
        await CommitTextStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: false, horizontal, tryReadVertical: null);
    }

    private async Task CommitPersist(Func<Task> work)
    {
        await _persist(work);
        _tools.CompletePropertyChange();
    }

    private void Observe(Task work)
    {
        DiscardedTaskFault.Observe(work, _textBoxBar.Dispatcher, _report);
    }

    private delegate bool TryReadVerticalAlignment(out VerticalAlignment vertical);
}
