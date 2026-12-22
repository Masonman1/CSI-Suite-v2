using System.Windows;
using System.Windows.Media;
using Common.Core;
using PdfViewer.Surface;

namespace PdfViewer;

internal sealed class SurfacePropertyBar
{
    private readonly SurfacePropertyCommit _commit;
    private readonly SurfacePropertyView _view;
    private readonly Func<Func<Task>, Task> _persist;
    private readonly Func<PageSurface?> _page;
    private readonly Func<SurfaceToolDefaults?> _active;
    private readonly TextBoxPropertyBar _textBoxBar;
    private readonly TypewriterPropertyBar _typewriterBar;
    private readonly ShapePropertyBar _shapeBar;
    private readonly RectCloudPropertyBar _rectCloudBar;
    private readonly CalloutPropertyBar _calloutBar;
    private readonly HighlightPropertyBar _highlightBar;
    private readonly StrikePropertyBar _strikeBar;
    private bool _refreshing;

    public SurfacePropertyBar(
        FrameworkElement root,
        SurfacePropertyCommit commit,
        SurfacePropertyView view,
        Func<Func<Task>, Task> persist,
        Func<PageSurface?> page,
        Func<SurfaceToolDefaults?> active)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(persist);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(active);
        _commit = commit;
        _view = view;
        _persist = persist;
        _page = page;
        _active = active;
        _textBoxBar = Required<TextBoxPropertyBar>(root, "TextBoxPropertyBar");
        _typewriterBar = Required<TypewriterPropertyBar>(root, "TypewriterPropertyBar");
        _shapeBar = Required<ShapePropertyBar>(root, "ShapePropertyBar");
        _rectCloudBar = Required<RectCloudPropertyBar>(root, "RectCloudPropertyBar");
        _calloutBar = Required<CalloutPropertyBar>(root, "CalloutPropertyBar");
        _highlightBar = Required<HighlightPropertyBar>(root, "HighlightPropertyBar");
        _strikeBar = Required<StrikePropertyBar>(root, "StrikePropertyBar");
        _textBoxBar.Attach(
            OnTextColor,
            OnTextBoxFontSize,
            OnTextBoxBold,
            OnTextBoxItalic,
            OnTextBoxUnderline,
            OnTextBoxAlign,
            OnTextBoxVerticalAlignment,
            OnTextBoxBorderColor,
            OnTextBoxBorderThickness,
            OnTextBoxFillColor,
            OnTextBoxFillOpacity);
        _typewriterBar.Attach(
            OnTypewriterTextColor,
            OnTypewriterFontSize,
            OnTypewriterBold,
            OnTypewriterItalic,
            OnTypewriterUnderline,
            OnTypewriterAlign);
        _shapeBar.Attach(OnShapeColor, OnShapeThickness, OnShapeArrowSize);
        _rectCloudBar.Attach(
            OnRectCloudColor,
            OnRectCloudThickness,
            OnRectCloudFillColor,
            OnRectCloudFillOpacity,
            OnRectCloudScallop,
            OnRectCloudInvert);
        _highlightBar.Attach(OnHighlightColor, OnHighlightOpacity);
        _strikeBar.Attach(OnStrikeColor, OnStrikeThickness);
        _calloutBar.Attach(
            OnCalloutTextColor,
            OnCalloutFontSize,
            OnCalloutBold,
            OnCalloutItalic,
            OnCalloutUnderline,
            OnCalloutAlign,
            OnCalloutVerticalAlignment,
            OnCalloutBorderColor,
            OnCalloutBorderThickness,
            OnCalloutFillColor,
            OnCalloutFillOpacity);
    }

    public void Show()
    {
        _refreshing = true;
        try
        {
            HidePropertyBars();
            if (_view.ShowsTextBoxBar(_page(), _active())
                && _view.TryViewText(_page(), _active(), out var textBoxSize, out var textBoxColor))
            {
                _textBoxBar.Visibility = Visibility.Visible;
                _textBoxBar.ShowTextColor(textBoxColor);
                if (_view.TryViewTextBorder(_page(), _active(), out var textBoxBorder))
                {
                    _textBoxBar.ShowBorderColor(textBoxBorder);
                }

                _textBoxBar.ShowFontSize(textBoxSize);
                if (_view.TryViewTextStyle(_page(), _active(), out _, out _, out _, out _, out var textBoxVertical))
                {
                    _textBoxBar.ShowVertical(textBoxVertical);
                }

                if (_view.TryViewFill(_page(), _active(), out var textBoxFill, out var textBoxFillOpacity))
                {
                    _textBoxBar.ShowFill(textBoxFill, textBoxFillOpacity);
                }

                if (_view.TryViewBorderThickness(_page(), _active(), out var textBoxThickness))
                {
                    _textBoxBar.ShowBorderThickness(textBoxThickness);
                }

                return;
            }

            if (_view.ShowsTypewriterBar(_page(), _active())
                && _view.TryViewText(_page(), _active(), out var typewriterSize, out var typewriterColor))
            {
                _typewriterBar.Visibility = Visibility.Visible;
                _typewriterBar.Show(typewriterSize, typewriterColor);
                return;
            }

            if (_view.ShowsCalloutBar(_page(), _active())
                && _view.TryViewCallout(_page(), _active(), out var calloutSize, out var callout))
            {
                _calloutBar.Visibility = Visibility.Visible;
                _calloutBar.ShowTextColor(callout.Text);
                _calloutBar.ShowBorderColor(callout.Border);
                _calloutBar.ShowFill(callout.Fill, callout.FillOpacity);
                _calloutBar.ShowFontSize(calloutSize);
                _calloutBar.ShowBorderThickness(callout.Thickness);
                if (_view.TryViewTextStyle(_page(), _active(), out _, out _, out _, out _, out var calloutVertical))
                {
                    _calloutBar.ShowVertical(calloutVertical);
                }

                return;
            }

            if (_view.ShowsHighlightBar(_page(), _active())
                && _view.TryViewHighlight(_page(), _active(), out var highlightColor, out var highlightOpacity))
            {
                _highlightBar.Visibility = Visibility.Visible;
                _highlightBar.Show(highlightColor, highlightOpacity);
                return;
            }

            if (_view.ShowsStrikeBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var strikeColor, out var strikeThickness))
            {
                _strikeBar.Visibility = Visibility.Visible;
                _strikeBar.Show(strikeColor, strikeThickness);
                return;
            }

            if (_view.ShowsRectCloudBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var rectColor, out var rectThickness))
            {
                _rectCloudBar.Visibility = Visibility.Visible;
                _rectCloudBar.ShowStroke(rectColor, rectThickness);
                if (_view.TryViewFill(_page(), _active(), out var rectFill, out var rectFillOpacity))
                {
                    _rectCloudBar.ShowFill(rectFill, rectFillOpacity);
                }

                var showScallop = _view.TryViewScallop(_page(), _active(), out var scallop);
                _rectCloudBar.ShowScallop(showScallop, scallop);
                return;
            }

            if (_view.ShowsShapeBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var shapeColor, out var shapeThickness))
            {
                _shapeBar.Visibility = Visibility.Visible;
                var showArrowSize = _view.TryViewArrowSize(_page(), _active(), out var arrowSize);
                _shapeBar.Show(shapeColor, shapeThickness, showArrowSize, arrowSize);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void OnHighlightColor()
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out var color, out _))
        {
            return;
        }

        _highlightBar.OpenColor(color, CommitHighlightColor);
    }

    private async Task CommitHighlightColor(Color chosen)
    {
        await _persist(() => _commit.HighlightAsync(_page(), _active(), chosen));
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

    private void OpenStrokeColor(Action<Color, Func<Color, Task>> open)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
        {
            return;
        }

        open(color, chosen => CommitStrokeColor(chosen, thickness));
    }

    private async Task CommitStrokeColor(Color chosen, double thickness)
    {
        await _persist(() => _commit.StrokeAsync(_page(), _active(), chosen, thickness));
    }

    private void OnTextColor()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        _textBoxBar.OpenTextColor(color, chosen => CommitTextColor(fontSize, chosen));
    }

    private void OnTextBoxBorderColor()
    {
        if (_refreshing || !_view.TryViewTextBorder(_page(), _active(), out var border))
        {
            return;
        }

        _textBoxBar.OpenBorderColor(border, CommitTextBoxBorderColor);
    }

    private async Task CommitTextBoxBorderColor(Color chosen)
    {
        await _persist(() => _commit.TextBorderAsync(_page(), _active(), chosen));
    }

    private void OnTypewriterTextColor()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        _typewriterBar.OpenColor(color, chosen => CommitTextColor(fontSize, chosen));
    }

    private void OnCalloutBorderColor()
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        _calloutBar.OpenBorderColor(callout.Border, chosen => CommitCalloutBorderColor(callout, chosen));
    }

    private async Task CommitCalloutBorderColor(SurfaceCallout callout, Color chosen)
    {
        await _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithBorder(chosen)));
    }

    private void OnCalloutTextColor()
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        _calloutBar.OpenTextColor(callout.Text, chosen => CommitCalloutTextColor(callout, chosen));
    }

    private async Task CommitCalloutTextColor(SurfaceCallout callout, Color chosen)
    {
        await _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithText(chosen)));
    }

    private void OnCalloutFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _calloutBar.OpenFillColor(fill, chosen => CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity)));
    }

    private void OnRectCloudFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _rectCloudBar.OpenFillColor(fill, chosen => CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity)));
    }

    private void OnTextBoxFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _textBoxBar.OpenFillColor(fill, chosen => CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity)));
    }

    private async Task OnCalloutFillOpacity()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBar.FillOpacityText, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            Show();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await _persist(() => _commit.FillAsync(_page(), _active(), fill, entered));
    }

    private async Task OnRectCloudFillOpacity()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_rectCloudBar.FillOpacityText, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            Show();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await _persist(() => _commit.FillAsync(_page(), _active(), fill, entered));
    }

    private async Task OnTextBoxFillOpacity()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_textBoxBar.FillOpacityText, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            Show();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await _persist(() => _commit.FillAsync(_page(), _active(), fill, entered));
    }

    private async Task OnRectCloudScallop()
    {
        if (_refreshing || !_view.TryViewScallop(_page(), _active(), out var scallop))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_rectCloudBar.ScallopText, out var entered) || !SurfaceStroke.IsScallop(entered))
        {
            Show();
            return;
        }

        if (entered == scallop)
        {
            return;
        }

        await _persist(() => _commit.ScallopAsync(_page(), _active(), entered));
    }

    private async Task OnShapeArrowSize()
    {
        if (_refreshing || !_view.TryViewArrowSize(_page(), _active(), out var arrowSize))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_shapeBar.ArrowSizeText, out var entered) || !SurfaceStroke.IsArrowSize(entered))
        {
            Show();
            return;
        }

        if (entered == arrowSize)
        {
            return;
        }

        await _persist(() => _commit.ArrowSizeAsync(_page(), _active(), entered));
    }

    private async Task OnRectCloudInvert()
    {
        if (_refreshing || !_view.TryViewInvert(_page(), _active(), out var invert))
        {
            return;
        }

        await _persist(() => _commit.InvertAsync(_page(), _active(), !invert));
    }

    private async Task OnCalloutBorderThickness()
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBar.BorderThicknessText, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await _persist(() => _commit.BorderThicknessAsync(_page(), _active(), entered));
    }

    private async Task OnTextBoxBorderThickness()
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_textBoxBar.BorderThicknessText, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await _persist(() => _commit.BorderThicknessAsync(_page(), _active(), entered));
    }

    private async Task OnHighlightOpacity()
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out _, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_highlightBar.OpacityText, out var entered) || !SurfaceHighlightDefaults.IsOpacity(entered))
        {
            Show();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await _persist(() => _commit.HighlightOpacityAsync(_page(), _active(), entered));
    }

    private async Task OnCalloutFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show();
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await _persist(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private async Task OnTextBoxFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_textBoxBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show();
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await _persist(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private async Task OnTypewriterFontSize()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_typewriterBar.FontSizeText, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show();
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await _persist(() => _commit.TextAsync(_page(), _active(), entered, color));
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
            Show();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await _persist(() => _commit.StrokeAsync(_page(), _active(), color, entered));
    }

    private void HidePropertyBars()
    {
        _textBoxBar.Visibility = Visibility.Collapsed;
        _typewriterBar.Visibility = Visibility.Collapsed;
        _shapeBar.Visibility = Visibility.Collapsed;
        _rectCloudBar.Visibility = Visibility.Collapsed;
        _calloutBar.Visibility = Visibility.Collapsed;
        _highlightBar.Visibility = Visibility.Collapsed;
        _strikeBar.Visibility = Visibility.Collapsed;
    }

    private async Task OnTextBoxBold()
    {
        await CommitTextBoxStyleAsync(true, false, false, null);
    }

    private async Task OnTextBoxItalic()
    {
        await CommitTextBoxStyleAsync(false, true, false, null);
    }

    private async Task OnTextBoxUnderline()
    {
        await CommitTextBoxStyleAsync(false, false, true, null);
    }

    private async Task OnTextBoxAlign(HorizontalAlignment? horizontal)
    {
        await CommitTextBoxStyleAsync(false, false, false, horizontal);
    }

    private async Task OnTextBoxVerticalAlignment()
    {
        await CommitTextBoxStyleAsync(false, false, false, null);
    }

    private async Task OnCalloutBold()
    {
        await CommitCalloutStyleAsync(true, false, false, null);
    }

    private async Task OnCalloutItalic()
    {
        await CommitCalloutStyleAsync(false, true, false, null);
    }

    private async Task OnCalloutUnderline()
    {
        await CommitCalloutStyleAsync(false, false, true, null);
    }

    private async Task OnCalloutAlign(HorizontalAlignment? horizontal)
    {
        await CommitCalloutStyleAsync(false, false, false, horizontal);
    }

    private async Task OnCalloutVerticalAlignment()
    {
        await CommitCalloutStyleAsync(false, false, false, null);
    }

    private async Task CommitCalloutStyleAsync(
        bool toggleBold,
        bool toggleItalic,
        bool toggleUnderline,
        HorizontalAlignment? horizontal)
    {
        if (_refreshing || !_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var currentHorizontal, out var vertical))
        {
            return;
        }

        var nextBold = toggleBold ? !bold : bold;
        var nextItalic = toggleItalic ? !italic : italic;
        var nextUnderline = toggleUnderline ? !underline : underline;
        var nextHorizontal = horizontal ?? currentHorizontal;
        var nextVertical = _calloutBar.TryReadVertical(out var readVertical)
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

        await _persist(() => _commit.TextStyleAsync(
            _page(),
            _active(),
            nextBold,
            nextItalic,
            nextUnderline,
            nextHorizontal,
            nextVertical));
    }

    private async Task CommitTextBoxStyleAsync(
        bool toggleBold,
        bool toggleItalic,
        bool toggleUnderline,
        HorizontalAlignment? horizontal)
    {
        if (_refreshing || !_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var currentHorizontal, out var vertical))
        {
            return;
        }

        var nextBold = toggleBold ? !bold : bold;
        var nextItalic = toggleItalic ? !italic : italic;
        var nextUnderline = toggleUnderline ? !underline : underline;
        var nextHorizontal = horizontal ?? currentHorizontal;
        var nextVertical = _textBoxBar.TryReadVertical(out var readVertical)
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

        await _persist(() => _commit.TextStyleAsync(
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
        await _persist(() => _commit.TextAsync(_page(), _active(), fontSize, chosen));
    }

    private async Task CommitTextBoxFill(Color chosen, double opacity)
    {
        await _persist(() => _commit.FillAsync(_page(), _active(), chosen, opacity));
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
        await CommitTypewriterStyleAsync(toggleBold: true, toggleItalic: false, toggleUnderline: false, horizontal: null);
    }

    private async Task OnTypewriterItalic()
    {
        await CommitTypewriterStyleAsync(toggleBold: false, toggleItalic: true, toggleUnderline: false, horizontal: null);
    }

    private async Task OnTypewriterUnderline()
    {
        await CommitTypewriterStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: true, horizontal: null);
    }

    private async Task OnTypewriterAlign(HorizontalAlignment? horizontal)
    {
        await CommitTypewriterStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: false, horizontal);
    }

    private async Task CommitTypewriterStyleAsync(
        bool toggleBold,
        bool toggleItalic,
        bool toggleUnderline,
        HorizontalAlignment? horizontal)
    {
        if (_refreshing || !_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var currentHorizontal, out var vertical))
        {
            return;
        }

        var nextBold = toggleBold ? !bold : bold;
        var nextItalic = toggleItalic ? !italic : italic;
        var nextUnderline = toggleUnderline ? !underline : underline;
        var nextHorizontal = horizontal ?? currentHorizontal;
        if (nextBold == bold
            && nextItalic == italic
            && nextUnderline == underline
            && nextHorizontal == currentHorizontal)
        {
            return;
        }

        await _persist(() => _commit.TextStyleAsync(
            _page(),
            _active(),
            nextBold,
            nextItalic,
            nextUnderline,
            nextHorizontal,
            vertical));
    }

    private static T Required<T>(FrameworkElement root, string name)
        where T : class
    {
        return root.FindName(name) as T ?? throw new InvalidOperationException(name);
    }
}
