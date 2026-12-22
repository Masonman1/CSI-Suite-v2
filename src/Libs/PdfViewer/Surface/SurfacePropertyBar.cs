using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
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
    private readonly TextBox _calloutFontSizeBox;
    private readonly TextBox _shapeThicknessBox;
    private readonly TextBox _rectCloudThicknessBox;
    private readonly TextBox _strikeThicknessBox;
    private readonly TextBox _highlightOpacityBox;
    private readonly TextBox _rectCloudFillOpacityBox;
    private readonly TextBox _calloutFillOpacityBox;
    private readonly TextBox _rectCloudScallopBox;
    private readonly TextBox _shapeArrowSizeBox;
    private readonly TextBox _calloutBorderThicknessBox;
    private readonly Button _shapeColor;
    private readonly Line _shapeColorMark;
    private readonly Brush _shapeColorBorder;
    private readonly Button _rectCloudColor;
    private readonly Line _rectCloudColorMark;
    private readonly Brush _rectCloudColorBorder;
    private readonly Button _rectCloudFillColor;
    private readonly Line _rectCloudFillColorMark;
    private readonly Brush _rectCloudFillColorBorder;
    private readonly Border _rectCloudScallopSeparator;
    private readonly StackPanel _rectCloudScallopGroup;
    private readonly Button _rectCloudInvertButton;
    private readonly Border _shapeArrowSizeSeparator;
    private readonly StackPanel _shapeArrowSizeGroup;
    private readonly Button _strikeColor;
    private readonly Line _strikeColorMark;
    private readonly Brush _strikeColorBorder;
    private readonly Button _highlightColor;
    private readonly Line _highlightColorMark;
    private readonly Brush _highlightColorBorder;
    private readonly Button _calloutTextColor;
    private readonly Line _calloutTextColorMark;
    private readonly Brush _calloutTextColorBorder;
    private readonly Button _calloutBorderColor;
    private readonly Line _calloutBorderColorMark;
    private readonly Brush _calloutBorderColorBorder;
    private readonly Button _calloutFillColor;
    private readonly Line _calloutFillColorMark;
    private readonly Brush _calloutFillColorBorder;
    private readonly Button _calloutBoldButton;
    private readonly Button _calloutItalicButton;
    private readonly Button _calloutUnderlineButton;
    private readonly Button _calloutAlignLeftButton;
    private readonly Button _calloutAlignCenterButton;
    private readonly Button _calloutAlignRightButton;
    private readonly ComboBox _calloutVerticalAlignmentBox;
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
        _shapeColor = Required<Button>(_shapeBar, "ColorSwatch");
        _shapeColorMark = Required<Line>(_shapeBar, "ColorSwatchTransparentMark");
        _shapeColorBorder = _shapeColor.BorderBrush;
        _shapeThicknessBox = Required<TextBox>(_shapeBar, "ThicknessBox");
        _shapeArrowSizeBox = Required<TextBox>(_shapeBar, "ArrowSizeBox");
        _shapeArrowSizeSeparator = Required<Border>(_shapeBar, "ArrowSizeSeparator");
        _shapeArrowSizeGroup = Required<StackPanel>(_shapeBar, "ArrowSizeGroup");
        _rectCloudColor = Required<Button>(_rectCloudBar, "ColorSwatch");
        _rectCloudColorMark = Required<Line>(_rectCloudBar, "ColorSwatchTransparentMark");
        _rectCloudColorBorder = _rectCloudColor.BorderBrush;
        _rectCloudThicknessBox = Required<TextBox>(_rectCloudBar, "ThicknessBox");
        _rectCloudFillColor = Required<Button>(_rectCloudBar, "FillColorSwatch");
        _rectCloudFillColorMark = Required<Line>(_rectCloudBar, "FillColorSwatchTransparentMark");
        _rectCloudFillColorBorder = _rectCloudFillColor.BorderBrush;
        _rectCloudFillOpacityBox = Required<TextBox>(_rectCloudBar, "FillOpacityBox");
        _rectCloudScallopBox = Required<TextBox>(_rectCloudBar, "ScallopBox");
        _rectCloudScallopSeparator = Required<Border>(_rectCloudBar, "ScallopSeparator");
        _rectCloudScallopGroup = Required<StackPanel>(_rectCloudBar, "ScallopGroup");
        _rectCloudInvertButton = Required<Button>(_rectCloudBar, "InvertButton");
        _strikeColor = Required<Button>(_strikeBar, "ColorSwatch");
        _strikeColorMark = Required<Line>(_strikeBar, "ColorSwatchTransparentMark");
        _strikeColorBorder = _strikeColor.BorderBrush;
        _strikeThicknessBox = Required<TextBox>(_strikeBar, "ThicknessBox");
        _highlightColor = Required<Button>(_highlightBar, "ColorSwatch");
        _highlightColorMark = Required<Line>(_highlightBar, "ColorSwatchTransparentMark");
        _highlightColorBorder = _highlightColor.BorderBrush;
        _highlightOpacityBox = Required<TextBox>(_highlightBar, "OpacityBox");
        _calloutTextColor = Required<Button>(_calloutBar, "TextColorSwatch");
        _calloutTextColorMark = Required<Line>(_calloutBar, "TextColorSwatchTransparentMark");
        _calloutTextColorBorder = _calloutTextColor.BorderBrush;
        _calloutFontSizeBox = Required<TextBox>(_calloutBar, "FontSizeBox");
        _calloutBoldButton = Required<Button>(_calloutBar, "BoldButton");
        _calloutItalicButton = Required<Button>(_calloutBar, "ItalicButton");
        _calloutUnderlineButton = Required<Button>(_calloutBar, "UnderlineButton");
        _calloutAlignLeftButton = Required<Button>(_calloutBar, "AlignLeftButton");
        _calloutAlignCenterButton = Required<Button>(_calloutBar, "AlignCenterButton");
        _calloutAlignRightButton = Required<Button>(_calloutBar, "AlignRightButton");
        _calloutVerticalAlignmentBox = Required<ComboBox>(_calloutBar, "VerticalAlignmentBox");
        _calloutBorderColor = Required<Button>(_calloutBar, "BorderColorSwatch");
        _calloutBorderColorMark = Required<Line>(_calloutBar, "BorderColorSwatchTransparentMark");
        _calloutBorderColorBorder = _calloutBorderColor.BorderBrush;
        _calloutBorderThicknessBox = Required<TextBox>(_calloutBar, "BorderThicknessBox");
        _calloutFillColor = Required<Button>(_calloutBar, "FillColorSwatch");
        _calloutFillColorMark = Required<Line>(_calloutBar, "FillColorSwatchTransparentMark");
        _calloutFillColorBorder = _calloutFillColor.BorderBrush;
        _calloutFillOpacityBox = Required<TextBox>(_calloutBar, "FillOpacityBox");
        _calloutFontSizeBox.LostFocus += OnFontSize;
        _shapeColor.Click += OnStrokeColor;
        _rectCloudColor.Click += OnStrokeColor;
        _strikeColor.Click += OnStrokeColor;
        _highlightColor.Click += OnHighlightColor;
        _rectCloudFillColor.Click += OnFillColor;
        _calloutFillColor.Click += OnFillColor;
        _calloutBorderColor.Click += OnCalloutBorderColor;
        _calloutTextColor.Click += OnCalloutTextColor;
        _shapeThicknessBox.LostFocus += OnThickness;
        _rectCloudThicknessBox.LostFocus += OnThickness;
        _strikeThicknessBox.LostFocus += OnThickness;
        _highlightOpacityBox.LostFocus += OnHighlightOpacity;
        _rectCloudFillOpacityBox.LostFocus += OnFillOpacity;
        _calloutFillOpacityBox.LostFocus += OnFillOpacity;
        _rectCloudScallopBox.LostFocus += OnScallop;
        _shapeArrowSizeBox.LostFocus += OnArrowSize;
        _rectCloudInvertButton.Click += OnInvert;
        _calloutBorderThicknessBox.LostFocus += OnBorderThickness;
        _calloutBoldButton.Click += OnCalloutBold;
        _calloutItalicButton.Click += OnCalloutItalic;
        _calloutUnderlineButton.Click += OnCalloutUnderline;
        _calloutAlignLeftButton.Click += OnCalloutAlign;
        _calloutAlignCenterButton.Click += OnCalloutAlign;
        _calloutAlignRightButton.Click += OnCalloutAlign;
        _calloutVerticalAlignmentBox.SelectionChanged += OnCalloutVerticalAlignment;
        foreach (var box in new[]
        {
            _calloutFontSizeBox,
            _shapeThicknessBox,
            _rectCloudThicknessBox,
            _strikeThicknessBox,
            _highlightOpacityBox,
            _rectCloudFillOpacityBox,
            _calloutFillOpacityBox,
            _rectCloudScallopBox,
            _shapeArrowSizeBox,
            _calloutBorderThicknessBox
        })
        {
            PropertyNumericEnter.Attach(box);
            PropertyTextSelect.Attach(box);
        }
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
                PropertyBarColor.Show(_calloutTextColor, _calloutTextColorMark, _calloutTextColorBorder, callout.Text);
                PropertyBarColor.Show(_calloutBorderColor, _calloutBorderColorMark, _calloutBorderColorBorder, callout.Border);
                PropertyBarColor.Show(_calloutFillColor, _calloutFillColorMark, _calloutFillColorBorder, callout.Fill);
                _calloutFontSizeBox.Text = InvariantNumber.Text(calloutSize);
                _calloutFillOpacityBox.Text = InvariantNumber.Text(callout.FillOpacity);
                _calloutBorderThicknessBox.Text = InvariantNumber.Text(callout.Thickness);
                ShowVertical(_calloutVerticalAlignmentBox);
                return;
            }

            if (_view.ShowsHighlightBar(_page(), _active())
                && _view.TryViewHighlight(_page(), _active(), out var highlightColor, out var highlightOpacity))
            {
                _highlightBar.Visibility = Visibility.Visible;
                PropertyBarColor.Show(_highlightColor, _highlightColorMark, _highlightColorBorder, highlightColor);
                _highlightOpacityBox.Text = InvariantNumber.Text(highlightOpacity);
                return;
            }

            if (_view.ShowsStrikeBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var strikeColor, out var strikeThickness))
            {
                _strikeBar.Visibility = Visibility.Visible;
                PropertyBarColor.Show(_strikeColor, _strikeColorMark, _strikeColorBorder, strikeColor);
                _strikeThicknessBox.Text = InvariantNumber.Text(strikeThickness);
                return;
            }

            if (_view.ShowsRectCloudBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var rectColor, out var rectThickness))
            {
                _rectCloudBar.Visibility = Visibility.Visible;
                PropertyBarColor.Show(_rectCloudColor, _rectCloudColorMark, _rectCloudColorBorder, rectColor);
                _rectCloudThicknessBox.Text = InvariantNumber.Text(rectThickness);
                if (_view.TryViewFill(_page(), _active(), out var rectFill, out var rectFillOpacity))
                {
                    PropertyBarColor.Show(_rectCloudFillColor, _rectCloudFillColorMark, _rectCloudFillColorBorder, rectFill);
                    _rectCloudFillOpacityBox.Text = InvariantNumber.Text(rectFillOpacity);
                }

                var showScallop = _view.TryViewScallop(_page(), _active(), out var scallop);
                _rectCloudScallopSeparator.Visibility = showScallop ? Visibility.Visible : Visibility.Collapsed;
                _rectCloudScallopGroup.Visibility = showScallop ? Visibility.Visible : Visibility.Collapsed;
                if (showScallop)
                {
                    _rectCloudScallopBox.Text = InvariantNumber.Text(scallop);
                }

                return;
            }

            if (_view.ShowsShapeBar(_page(), _active())
                && _view.TryViewStroke(_page(), _active(), out var shapeColor, out var shapeThickness))
            {
                _shapeBar.Visibility = Visibility.Visible;
                PropertyBarColor.Show(_shapeColor, _shapeColorMark, _shapeColorBorder, shapeColor);
                _shapeThicknessBox.Text = InvariantNumber.Text(shapeThickness);
                var showArrowSize = _view.TryViewArrowSize(_page(), _active(), out var arrowSize);
                _shapeArrowSizeSeparator.Visibility = showArrowSize ? Visibility.Visible : Visibility.Collapsed;
                _shapeArrowSizeGroup.Visibility = showArrowSize ? Visibility.Visible : Visibility.Collapsed;
                if (showArrowSize)
                {
                    _shapeArrowSizeBox.Text = InvariantNumber.Text(arrowSize);
                }
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void OnHighlightColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out var color, out _))
        {
            return;
        }

        MarkupColorPalette.Open(_highlightColor, color, chosen =>
        {
            PropertyBarColor.Show(_highlightColor, _highlightColorMark, _highlightColorBorder, chosen);
            _ = _persist(() => _commit.HighlightAsync(_page(), _active(), chosen));
        });
    }

    private void OnStrokeColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
        {
            return;
        }

        var button = ActiveStrokeColor();
        MarkupColorPalette.Open(button, color, chosen =>
        {
            ShowStrokeColor(chosen);
            _ = _persist(() => _commit.StrokeAsync(_page(), _active(), chosen, thickness));
        });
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

        _textBoxBar.OpenBorderColor(border, chosen =>
        {
            _ = _persist(() => _commit.TextBorderAsync(_page(), _active(), chosen));
        });
    }

    private void OnTypewriterTextColor()
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        _typewriterBar.OpenColor(color, chosen => CommitTextColor(fontSize, chosen));
    }

    private void OnCalloutBorderColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        MarkupColorPalette.Open(_calloutBorderColor, callout.Border, chosen =>
        {
            PropertyBarColor.Show(_calloutBorderColor, _calloutBorderColorMark, _calloutBorderColorBorder, chosen);
            _ = _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithBorder(chosen)));
        });
    }

    private void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        MarkupColorPalette.Open(_calloutTextColor, callout.Text, chosen =>
        {
            PropertyBarColor.Show(_calloutTextColor, _calloutTextColorMark, _calloutTextColorBorder, chosen);
            _ = _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithText(chosen)));
        });
    }

    private void OnFillColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        var button = ActiveFillColor();
        MarkupColorPalette.Open(button, fill, chosen =>
        {
            ShowFillColor(chosen);
            _ = _persist(() => _commit.FillAsync(_page(), _active(), chosen, ShownFillOpacity(chosen, opacity)));
        });
    }

    private void OnTextBoxFillColor()
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        _textBoxBar.OpenFillColor(fill, chosen => CommitTextBoxFill(chosen, ShownFillOpacity(chosen, opacity)));
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        var opacityBox = ActiveFillOpacityBox();
        if (!InvariantNumber.TryRead(opacityBox.Text, out var entered) || !SurfaceCallout.IsOpacity(entered))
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

    private async void OnScallop(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewScallop(_page(), _active(), out var scallop))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_rectCloudScallopBox.Text, out var entered) || !SurfaceStroke.IsScallop(entered))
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

    private async void OnArrowSize(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewArrowSize(_page(), _active(), out var arrowSize))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_shapeArrowSizeBox.Text, out var entered) || !SurfaceStroke.IsArrowSize(entered))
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

    private async void OnInvert(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewInvert(_page(), _active(), out var invert))
        {
            return;
        }

        await _persist(() => _commit.InvertAsync(_page(), _active(), !invert));
    }

    private async void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutBorderThicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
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

    private async void OnHighlightOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out _, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_highlightOpacityBox.Text, out var entered) || !SurfaceHighlightDefaults.IsOpacity(entered))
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

    private async void OnFontSize(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_calloutFontSizeBox.Text, out var entered) || !SurfaceText.IsFontSize(entered))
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

    private async void OnThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
        {
            return;
        }

        var thicknessBox = ActiveStrokeThickness();
        if (!InvariantNumber.TryRead(thicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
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

    private TextBox ActiveStrokeThickness()
    {
        if (_view.ShowsShapeBar(_page(), _active()))
        {
            return _shapeThicknessBox;
        }

        if (_view.ShowsStrikeBar(_page(), _active()))
        {
            return _strikeThicknessBox;
        }

        return _rectCloudThicknessBox;
    }

    private Button ActiveStrokeColor()
    {
        if (_view.ShowsShapeBar(_page(), _active()))
        {
            return _shapeColor;
        }

        if (_view.ShowsStrikeBar(_page(), _active()))
        {
            return _strikeColor;
        }

        return _rectCloudColor;
    }

    private Button ActiveFillColor()
    {
        return _view.ShowsCalloutBar(_page(), _active()) ? _calloutFillColor : _rectCloudFillColor;
    }

    private TextBox ActiveFillOpacityBox()
    {
        if (_view.ShowsCalloutBar(_page(), _active()))
        {
            return _calloutFillOpacityBox;
        }

        return _rectCloudFillOpacityBox;
    }

    private void ShowStrokeColor(Color color)
    {
        if (_view.ShowsShapeBar(_page(), _active()))
        {
            PropertyBarColor.Show(_shapeColor, _shapeColorMark, _shapeColorBorder, color);
            return;
        }

        if (_view.ShowsStrikeBar(_page(), _active()))
        {
            PropertyBarColor.Show(_strikeColor, _strikeColorMark, _strikeColorBorder, color);
            return;
        }

        PropertyBarColor.Show(_rectCloudColor, _rectCloudColorMark, _rectCloudColorBorder, color);
    }

    private void ShowFillColor(Color color)
    {
        if (_view.ShowsCalloutBar(_page(), _active()))
        {
            PropertyBarColor.Show(_calloutFillColor, _calloutFillColorMark, _calloutFillColorBorder, color);
            return;
        }

        PropertyBarColor.Show(_rectCloudFillColor, _rectCloudFillColorMark, _rectCloudFillColorBorder, color);
    }

    private void ShowVertical(ComboBox box)
    {
        if (!_view.TryViewTextStyle(_page(), _active(), out _, out _, out _, out _, out var vertical))
        {
            return;
        }

        PropertyComboAlignment.Select(box, vertical.ToString());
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

    private async void OnCalloutBold(object sender, RoutedEventArgs e)
    {
        await CommitIconStyleAsync(_calloutVerticalAlignmentBox, true, false, false, null);
    }

    private async void OnCalloutItalic(object sender, RoutedEventArgs e)
    {
        await CommitIconStyleAsync(_calloutVerticalAlignmentBox, false, true, false, null);
    }

    private async void OnCalloutUnderline(object sender, RoutedEventArgs e)
    {
        await CommitIconStyleAsync(_calloutVerticalAlignmentBox, false, false, true, null);
    }

    private async void OnCalloutAlign(object sender, RoutedEventArgs e)
    {
        await CommitIconStyleAsync(
            _calloutVerticalAlignmentBox,
            false,
            false,
            false,
            PropertyBarAlign.Read(sender, _calloutAlignLeftButton, _calloutAlignCenterButton, _calloutAlignRightButton));
    }

    private async void OnCalloutVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        await CommitIconStyleAsync(_calloutVerticalAlignmentBox, false, false, false, null);
    }

    private async Task CommitIconStyleAsync(
        ComboBox verticalBox,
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
        var nextVertical = PropertyComboAlignment.TryRead(verticalBox, out VerticalAlignment readVertical)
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

    private void CommitTextColor(double fontSize, Color chosen)
    {
        _ = _persist(() => _commit.TextAsync(_page(), _active(), fontSize, chosen));
    }

    private void CommitTextBoxFill(Color chosen, double opacity)
    {
        _ = _persist(() => _commit.FillAsync(_page(), _active(), chosen, opacity));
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
