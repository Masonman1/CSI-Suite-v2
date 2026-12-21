using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
    private readonly StackPanel _strokeProperties;
    private readonly StackPanel _highlightProperties;
    private readonly StackPanel _textProperties;
    private readonly StackPanel _calloutProperties;
    private readonly StackPanel _fillProperties;
    private readonly StackPanel _scallopProperties;
    private readonly StackPanel _borderThicknessProperties;
    private readonly StackPanel _textStyleProperties;
    private readonly TextBoxPropertyBar _textBoxBar;
    private readonly TypewriterPropertyBar _typewriterBar;
    private readonly Button _colorButton;
    private readonly Button _highlightColorButton;
    private readonly Button _fillColorButton;
    private readonly Button _borderColorButton;
    private readonly Button _calloutTextButton;
    private readonly TextBox _thicknessBox;
    private readonly TextBox _highlightOpacityBox;
    private readonly TextBox _fontSizeBox;
    private readonly TextBox _textBoxFontSizeBox;
    private readonly TextBox _typewriterFontSizeBox;
    private readonly TextBox _fillOpacityBox;
    private readonly TextBox _textBoxFillOpacityBox;
    private readonly TextBox _scallopBox;
    private readonly TextBox _borderThicknessBox;
    private readonly TextBox _textBoxBorderThicknessBox;
    private readonly ToggleButton _boldButton;
    private readonly ToggleButton _italicButton;
    private readonly ToggleButton _underlineButton;
    private readonly ComboBox _horizontalAlignmentBox;
    private readonly ComboBox _verticalAlignmentBox;
    private readonly Button _textBoxColor;
    private readonly Line _textBoxColorMark;
    private readonly Brush _textBoxColorBorder;
    private readonly Button _textBoxBorderColor;
    private readonly Line _textBoxBorderColorMark;
    private readonly Brush _textBoxBorderColorBorder;
    private readonly Button _textBoxFillColor;
    private readonly Line _textBoxFillColorMark;
    private readonly Brush _textBoxFillColorBorder;
    private readonly Button _textBoxBoldButton;
    private readonly Button _textBoxItalicButton;
    private readonly Button _textBoxUnderlineButton;
    private readonly Button _textBoxAlignLeftButton;
    private readonly Button _textBoxAlignCenterButton;
    private readonly Button _textBoxAlignRightButton;
    private readonly ComboBox _textBoxVerticalAlignmentBox;
    private readonly Button _typewriterColor;
    private readonly Line _typewriterTransparentMark;
    private readonly Brush _typewriterSolidBorder;
    private readonly Button _typewriterBoldButton;
    private readonly Button _typewriterItalicButton;
    private readonly Button _typewriterUnderlineButton;
    private readonly Button _typewriterAlignLeftButton;
    private readonly Button _typewriterAlignCenterButton;
    private readonly Button _typewriterAlignRightButton;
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
        _strokeProperties = Required<StackPanel>(root, "StrokeProperties");
        _highlightProperties = Required<StackPanel>(root, "HighlightProperties");
        _textProperties = Required<StackPanel>(root, "TextProperties");
        _calloutProperties = Required<StackPanel>(root, "CalloutProperties");
        _fillProperties = Required<StackPanel>(root, "FillProperties");
        _scallopProperties = Required<StackPanel>(root, "ScallopProperties");
        _borderThicknessProperties = Required<StackPanel>(root, "BorderThicknessProperties");
        _textStyleProperties = Required<StackPanel>(root, "TextStyleProperties");
        _textBoxBar = Required<TextBoxPropertyBar>(root, "TextBoxPropertyBar");
        _typewriterBar = Required<TypewriterPropertyBar>(root, "TypewriterPropertyBar");
        _colorButton = Required<Button>(root, "ColorButton");
        _highlightColorButton = Required<Button>(root, "HighlightColorButton");
        _fillColorButton = Required<Button>(root, "FillColorButton");
        _borderColorButton = Required<Button>(root, "BorderColorButton");
        _calloutTextButton = Required<Button>(root, "CalloutTextButton");
        _thicknessBox = Required<TextBox>(root, "ThicknessBox");
        _highlightOpacityBox = Required<TextBox>(root, "HighlightOpacityBox");
        _fontSizeBox = Required<TextBox>(root, "FontSizeBox");
        _fillOpacityBox = Required<TextBox>(root, "FillOpacityBox");
        _scallopBox = Required<TextBox>(root, "ScallopBox");
        _borderThicknessBox = Required<TextBox>(root, "BorderThicknessBox");
        var textBoxControls = TextBoxControls(_textBoxBar);
        _textBoxColor = textBoxControls.Color;
        _textBoxColorMark = textBoxControls.ColorMark;
        _textBoxColorBorder = _textBoxColor.BorderBrush;
        _textBoxFontSizeBox = textBoxControls.FontSize;
        _textBoxBoldButton = textBoxControls.Bold;
        _textBoxItalicButton = textBoxControls.Italic;
        _textBoxUnderlineButton = textBoxControls.Underline;
        _textBoxAlignLeftButton = textBoxControls.AlignLeft;
        _textBoxAlignCenterButton = textBoxControls.AlignCenter;
        _textBoxAlignRightButton = textBoxControls.AlignRight;
        _textBoxVerticalAlignmentBox = textBoxControls.VerticalAlignment;
        _textBoxBorderColor = textBoxControls.BorderColor;
        _textBoxBorderColorMark = textBoxControls.BorderColorMark;
        _textBoxBorderColorBorder = _textBoxBorderColor.BorderBrush;
        _textBoxBorderThicknessBox = textBoxControls.BorderThickness;
        _textBoxFillColor = textBoxControls.FillColor;
        _textBoxFillColorMark = textBoxControls.FillColorMark;
        _textBoxFillColorBorder = _textBoxFillColor.BorderBrush;
        _textBoxFillOpacityBox = textBoxControls.FillOpacity;
        var typewriterControls = TypewriterControls(_typewriterBar);
        _typewriterColor = typewriterControls.Color;
        _typewriterTransparentMark = typewriterControls.TransparentMark;
        _typewriterSolidBorder = _typewriterColor.BorderBrush;
        _typewriterFontSizeBox = typewriterControls.FontSize;
        _typewriterBoldButton = typewriterControls.Bold;
        _typewriterItalicButton = typewriterControls.Italic;
        _typewriterUnderlineButton = typewriterControls.Underline;
        _typewriterAlignLeftButton = typewriterControls.AlignLeft;
        _typewriterAlignCenterButton = typewriterControls.AlignCenter;
        _typewriterAlignRightButton = typewriterControls.AlignRight;
        _boldButton = Required<ToggleButton>(root, "BoldButton");
        _italicButton = Required<ToggleButton>(root, "ItalicButton");
        _underlineButton = Required<ToggleButton>(root, "UnderlineButton");
        _horizontalAlignmentBox = Required<ComboBox>(root, "HorizontalAlignmentBox");
        _verticalAlignmentBox = Required<ComboBox>(root, "VerticalAlignmentBox");
        _colorButton.Click += OnColor;
        _highlightColorButton.Click += OnHighlightColor;
        _fillColorButton.Click += OnFillColor;
        _borderColorButton.Click += OnBorderColor;
        _calloutTextButton.Click += OnCalloutTextColor;
        _thicknessBox.LostFocus += OnThickness;
        _highlightOpacityBox.LostFocus += OnHighlightOpacity;
        _fontSizeBox.LostFocus += OnFontSize;
        _textBoxFontSizeBox.LostFocus += OnFontSize;
        _typewriterFontSizeBox.LostFocus += OnFontSize;
        _textBoxColor.Click += OnTextColor;
        _textBoxBorderColor.Click += OnTextBoxBorderColor;
        _textBoxFillColor.Click += OnTextBoxFillColor;
        _typewriterColor.Click += OnTypewriterTextColor;
        _fillOpacityBox.LostFocus += OnFillOpacity;
        _textBoxFillOpacityBox.LostFocus += OnFillOpacity;
        _scallopBox.LostFocus += OnScallop;
        _borderThicknessBox.LostFocus += OnBorderThickness;
        _textBoxBorderThicknessBox.LostFocus += OnBorderThickness;
        _boldButton.Click += OnBold;
        _italicButton.Click += OnItalic;
        _underlineButton.Click += OnUnderline;
        _horizontalAlignmentBox.SelectionChanged += OnAlignment;
        _verticalAlignmentBox.SelectionChanged += OnAlignment;
        _textBoxBoldButton.Click += OnTextBoxBold;
        _textBoxItalicButton.Click += OnTextBoxItalic;
        _textBoxUnderlineButton.Click += OnTextBoxUnderline;
        _textBoxAlignLeftButton.Click += OnTextBoxAlign;
        _textBoxAlignCenterButton.Click += OnTextBoxAlign;
        _textBoxAlignRightButton.Click += OnTextBoxAlign;
        _textBoxVerticalAlignmentBox.SelectionChanged += OnTextBoxVerticalAlignment;
        _typewriterBoldButton.Click += OnTypewriterBold;
        _typewriterItalicButton.Click += OnTypewriterItalic;
        _typewriterUnderlineButton.Click += OnTypewriterUnderline;
        _typewriterAlignLeftButton.Click += OnTypewriterAlign;
        _typewriterAlignCenterButton.Click += OnTypewriterAlign;
        _typewriterAlignRightButton.Click += OnTypewriterAlign;
    }

    public void Show()
    {
        _refreshing = true;
        try
        {
            HidePropertyPanels();
            if (_view.ShowsTextBoxBar(_page(), _active())
                && _view.TryViewText(_page(), _active(), out var textBoxSize, out var textBoxColor))
            {
                _textBoxBar.Visibility = Visibility.Visible;
                ShowColor(_textBoxColor, _textBoxColorMark, _textBoxColorBorder, textBoxColor);
                ShowColor(_textBoxBorderColor, _textBoxBorderColorMark, _textBoxBorderColorBorder, textBoxColor);
                _textBoxFontSizeBox.Text = InvariantNumber.Text(textBoxSize);
                ShowTextBoxStyle();
                if (_view.TryViewFill(_page(), _active(), out var textBoxFill, out var textBoxFillOpacity))
                {
                    ShowColor(_textBoxFillColor, _textBoxFillColorMark, _textBoxFillColorBorder, textBoxFill);
                    _textBoxFillOpacityBox.Text = InvariantNumber.Text(textBoxFillOpacity);
                }

                if (_view.TryViewBorderThickness(_page(), _active(), out var textBoxThickness))
                {
                    _textBoxBorderThicknessBox.Text = InvariantNumber.Text(textBoxThickness);
                }

                return;
            }

            if (_view.ShowsTypewriterBar(_page(), _active())
                && _view.TryViewText(_page(), _active(), out var typewriterSize, out var typewriterColor))
            {
                _typewriterBar.Visibility = Visibility.Visible;
                ShowColor(_typewriterColor, _typewriterTransparentMark, _typewriterSolidBorder, typewriterColor);
                _typewriterFontSizeBox.Text = InvariantNumber.Text(typewriterSize);
                return;
            }

            if (_view.TryViewHighlight(_page(), _active(), out var highlightColor, out var highlightOpacity))
            {
                _highlightProperties.Visibility = Visibility.Visible;
                _highlightColorButton.Background = new SolidColorBrush(highlightColor);
                _highlightOpacityBox.Text = InvariantNumber.Text(highlightOpacity);
                return;
            }

            if (_view.TryViewCallout(_page(), _active(), out var calloutSize, out var callout))
            {
                _textProperties.Visibility = Visibility.Visible;
                _calloutProperties.Visibility = Visibility.Visible;
                _fillProperties.Visibility = Visibility.Visible;
                _borderThicknessProperties.Visibility = Visibility.Visible;
                _fontSizeBox.Text = InvariantNumber.Text(calloutSize);
                _borderColorButton.Background = new SolidColorBrush(callout.Border);
                _calloutTextButton.Background = new SolidColorBrush(callout.Text);
                _fillColorButton.Background = new SolidColorBrush(callout.Fill);
                _fillOpacityBox.Text = InvariantNumber.Text(callout.FillOpacity);
                _borderThicknessBox.Text = InvariantNumber.Text(callout.Thickness);
                ApplyTextStyle();
                return;
            }

            if (!_view.TryViewStroke(_page(), _active(), out var color, out var thickness))
            {
                return;
            }

            _strokeProperties.Visibility = Visibility.Visible;
            _colorButton.Background = new SolidColorBrush(color);
            _thicknessBox.Text = InvariantNumber.Text(thickness);
            if (_view.TryViewFill(_page(), _active(), out var fill, out var fillOpacity))
            {
                _fillProperties.Visibility = Visibility.Visible;
                _fillColorButton.Background = new SolidColorBrush(fill);
                _fillOpacityBox.Text = InvariantNumber.Text(fillOpacity);
            }

            if (_view.TryViewScallop(_page(), _active(), out var scallop))
            {
                _scallopProperties.Visibility = Visibility.Visible;
                _scallopBox.Text = InvariantNumber.Text(scallop);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    private async void OnHighlightColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewHighlight(_page(), _active(), out var color, out _))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await _persist(() => _commit.HighlightAsync(_page(), _active(), MarkupColorDialog.Read(dialog)));
    }

    private async void OnColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewStroke(_page(), _active(), out var color, out _))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        var chosen = MarkupColorDialog.Read(dialog);
        if (!_view.TryViewStroke(_page(), _active(), out _, out var thickness))
        {
            return;
        }

        await _persist(() => _commit.StrokeAsync(_page(), _active(), chosen, thickness));
    }

    private void OnTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        MarkupColorPalette.Open(_textBoxColor, color, chosen => CommitTextColor(fontSize, chosen));
    }

    private void OnTextBoxBorderColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        MarkupColorPalette.Open(_textBoxBorderColor, color, chosen => CommitTextColor(fontSize, chosen));
    }

    private void OnTypewriterTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        MarkupColorPalette.Open(_typewriterColor, color, chosen => CommitTypewriterColor(fontSize, chosen));
    }

    private async void OnBorderColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Border);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithBorder(MarkupColorDialog.Read(dialog))));
    }

    private async void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewCallout(_page(), _active(), out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Text);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await _persist(() => _commit.CalloutAsync(_page(), _active(), callout.WithText(MarkupColorDialog.Read(dialog))));
    }

    private async void OnFillColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(fill);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await _persist(() => _commit.FillAsync(_page(), _active(), MarkupColorDialog.Read(dialog), opacity));
    }

    private void OnTextBoxFillColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        MarkupColorPalette.Open(_textBoxFillColor, fill, chosen => CommitTextBoxFill(chosen, opacity));
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewFill(_page(), _active(), out var fill, out var opacity))
        {
            return;
        }

        var opacityBox = _view.ShowsTextBoxBar(_page(), _active()) ? _textBoxFillOpacityBox : _fillOpacityBox;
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

    private async void OnScallop(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewScallop(_page(), _active(), out var scallop))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_scallopBox.Text, out var entered) || !SurfaceStroke.IsScallop(entered))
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

    private async void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewBorderThickness(_page(), _active(), out var thickness))
        {
            return;
        }

        var thicknessBox = _view.ShowsTextBoxBar(_page(), _active()) ? _textBoxBorderThicknessBox : _borderThicknessBox;
        if (!InvariantNumber.TryRead(thicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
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

    private async void OnBold(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnItalic(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnUnderline(object sender, RoutedEventArgs e)
    {
        await CommitTextStyleAsync();
    }

    private async void OnAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        await CommitTextStyleAsync();
    }

    private async void OnFontSize(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !_view.TryViewText(_page(), _active(), out var fontSize, out var color))
        {
            return;
        }

        var fontSizeBox = ActiveFontSizeBox();
        if (!InvariantNumber.TryRead(fontSizeBox.Text, out var entered) || !SurfaceText.IsFontSize(entered))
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

        if (!InvariantNumber.TryRead(_thicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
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

    private async Task CommitTextStyleAsync()
    {
        if (_refreshing || !_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var horizontal, out var vertical))
        {
            return;
        }

        var nextBold = _boldButton.IsChecked == true;
        var nextItalic = _italicButton.IsChecked == true;
        var nextUnderline = _underlineButton.IsChecked == true;
        var nextHorizontal = TryReadAlignment(_horizontalAlignmentBox, out HorizontalAlignment readHorizontal)
            ? readHorizontal
            : horizontal;
        var nextVertical = TryReadAlignment(_verticalAlignmentBox, out VerticalAlignment readVertical)
            ? readVertical
            : vertical;

        if (nextBold == bold
            && nextItalic == italic
            && nextUnderline == underline
            && nextHorizontal == horizontal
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

    private void HidePropertyPanels()
    {
        _strokeProperties.Visibility = Visibility.Collapsed;
        _highlightProperties.Visibility = Visibility.Collapsed;
        _textProperties.Visibility = Visibility.Collapsed;
        _calloutProperties.Visibility = Visibility.Collapsed;
        _fillProperties.Visibility = Visibility.Collapsed;
        _scallopProperties.Visibility = Visibility.Collapsed;
        _borderThicknessProperties.Visibility = Visibility.Collapsed;
        _textStyleProperties.Visibility = Visibility.Collapsed;
        _textBoxBar.Visibility = Visibility.Collapsed;
        _typewriterBar.Visibility = Visibility.Collapsed;
    }

    private void ApplyTextStyle()
    {
        _textStyleProperties.Visibility = Visibility.Visible;
        ShowTextStyle();
    }

    private TextBox ActiveFontSizeBox()
    {
        if (_view.ShowsTextBoxBar(_page(), _active()))
        {
            return _textBoxFontSizeBox;
        }

        if (_view.ShowsTypewriterBar(_page(), _active()))
        {
            return _typewriterFontSizeBox;
        }

        return _fontSizeBox;
    }

    private void ShowTextStyle()
    {
        if (!_view.TryViewTextStyle(_page(), _active(), out var bold, out var italic, out var underline, out var horizontal, out var vertical))
        {
            return;
        }

        _boldButton.IsChecked = bold;
        _italicButton.IsChecked = italic;
        _underlineButton.IsChecked = underline;
        SelectAlignment(_horizontalAlignmentBox, horizontal.ToString());
        SelectAlignment(_verticalAlignmentBox, vertical.ToString());
    }

    private static void SelectAlignment(ComboBox box, string value)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem choice && Equals(choice.Content, value))
            {
                box.SelectedItem = choice;
                return;
            }
        }
    }

    private static bool TryReadAlignment<T>(ComboBox box, out T alignment)
        where T : struct
    {
        alignment = default;
        if (box.SelectedItem is not ComboBoxItem choice || choice.Content is not string text)
        {
            return false;
        }

        return Enum.TryParse(text, ignoreCase: true, out alignment);
    }

    private async void OnTextBoxBold(object sender, RoutedEventArgs e)
    {
        await CommitTextBoxStyleAsync(toggleBold: true, toggleItalic: false, toggleUnderline: false, horizontal: null);
    }

    private async void OnTextBoxItalic(object sender, RoutedEventArgs e)
    {
        await CommitTextBoxStyleAsync(toggleBold: false, toggleItalic: true, toggleUnderline: false, horizontal: null);
    }

    private async void OnTextBoxUnderline(object sender, RoutedEventArgs e)
    {
        await CommitTextBoxStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: true, horizontal: null);
    }

    private async void OnTextBoxAlign(object sender, RoutedEventArgs e)
    {
        if (sender is not Button clicked)
        {
            return;
        }

        HorizontalAlignment? horizontal = null;
        if (ReferenceEquals(clicked, _textBoxAlignLeftButton))
        {
            horizontal = HorizontalAlignment.Left;
        }
        else if (ReferenceEquals(clicked, _textBoxAlignCenterButton))
        {
            horizontal = HorizontalAlignment.Center;
        }
        else if (ReferenceEquals(clicked, _textBoxAlignRightButton))
        {
            horizontal = HorizontalAlignment.Right;
        }

        await CommitTextBoxStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: false, horizontal);
    }

    private async void OnTextBoxVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        await CommitTextBoxStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: false, horizontal: null);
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
        var nextVertical = TryReadAlignment(_textBoxVerticalAlignmentBox, out VerticalAlignment readVertical)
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

    private void ShowTextBoxStyle()
    {
        if (!_view.TryViewTextStyle(_page(), _active(), out _, out _, out _, out _, out var vertical))
        {
            return;
        }

        SelectAlignment(_textBoxVerticalAlignmentBox, vertical.ToString());
    }

    private void CommitTextColor(double fontSize, Color chosen)
    {
        ShowColor(_textBoxColor, _textBoxColorMark, _textBoxColorBorder, chosen);
        ShowColor(_textBoxBorderColor, _textBoxBorderColorMark, _textBoxBorderColorBorder, chosen);
        _ = _persist(() => _commit.TextAsync(_page(), _active(), fontSize, chosen));
    }

    private void CommitTypewriterColor(double fontSize, Color chosen)
    {
        ShowColor(_typewriterColor, _typewriterTransparentMark, _typewriterSolidBorder, chosen);
        _ = _persist(() => _commit.TextAsync(_page(), _active(), fontSize, chosen));
    }

    private void CommitTextBoxFill(Color chosen, double opacity)
    {
        ShowColor(_textBoxFillColor, _textBoxFillColorMark, _textBoxFillColorBorder, chosen);
        _ = _persist(() => _commit.FillAsync(_page(), _active(), chosen, opacity));
    }

    private static void ShowColor(Button button, Line mark, Brush solidBorder, Color color)
    {
        if (color.A == 0)
        {
            button.Background = Brushes.Transparent;
            button.BorderBrush = Brushes.Black;
            mark.Visibility = Visibility.Visible;
            return;
        }

        button.Background = new SolidColorBrush(color);
        button.BorderBrush = solidBorder;
        mark.Visibility = Visibility.Collapsed;
    }

    private async void OnTypewriterBold(object sender, RoutedEventArgs e)
    {
        await CommitTypewriterStyleAsync(toggleBold: true, toggleItalic: false, toggleUnderline: false, horizontal: null);
    }

    private async void OnTypewriterItalic(object sender, RoutedEventArgs e)
    {
        await CommitTypewriterStyleAsync(toggleBold: false, toggleItalic: true, toggleUnderline: false, horizontal: null);
    }

    private async void OnTypewriterUnderline(object sender, RoutedEventArgs e)
    {
        await CommitTypewriterStyleAsync(toggleBold: false, toggleItalic: false, toggleUnderline: true, horizontal: null);
    }

    private async void OnTypewriterAlign(object sender, RoutedEventArgs e)
    {
        if (sender is not Button clicked)
        {
            return;
        }

        HorizontalAlignment? horizontal = null;
        if (ReferenceEquals(clicked, _typewriterAlignLeftButton))
        {
            horizontal = HorizontalAlignment.Left;
        }
        else if (ReferenceEquals(clicked, _typewriterAlignCenterButton))
        {
            horizontal = HorizontalAlignment.Center;
        }
        else if (ReferenceEquals(clicked, _typewriterAlignRightButton))
        {
            horizontal = HorizontalAlignment.Right;
        }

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

    private static (
        Button Color,
        Line ColorMark,
        TextBox FontSize,
        Button Bold,
        Button Italic,
        Button Underline,
        Button AlignLeft,
        Button AlignCenter,
        Button AlignRight,
        ComboBox VerticalAlignment,
        Button BorderColor,
        Line BorderColorMark,
        TextBox BorderThickness,
        Button FillColor,
        Line FillColorMark,
        TextBox FillOpacity) TextBoxControls(TextBoxPropertyBar bar)
    {
        if (bar.Content is not StackPanel panel || panel.Children.Count != 12)
        {
            throw new InvalidOperationException("TextBoxPropertyBar");
        }

        return (
            Required<Button>(bar, "TextColorSwatch"),
            Required<Line>(bar, "TextColorSwatchTransparentMark"),
            LabeledControl<TextBox>(panel, 2, "TextBoxPropertyBar"),
            LabeledControl<Button>(panel, 3, "TextBoxPropertyBar"),
            LabeledControl<Button>(panel, 4, "TextBoxPropertyBar"),
            LabeledControl<Button>(panel, 5, "TextBoxPropertyBar"),
            AlignButton(panel, 6, 0, "TextBoxPropertyBar"),
            AlignButton(panel, 6, 1, "TextBoxPropertyBar"),
            AlignButton(panel, 6, 2, "TextBoxPropertyBar"),
            LabeledControl<ComboBox>(panel, 7, "TextBoxPropertyBar"),
            Required<Button>(bar, "BorderColorSwatch"),
            Required<Line>(bar, "BorderColorSwatchTransparentMark"),
            LabeledControl<TextBox>(panel, 9, "TextBoxPropertyBar"),
            Required<Button>(bar, "FillColorSwatch"),
            Required<Line>(bar, "FillColorSwatchTransparentMark"),
            LabeledControl<TextBox>(panel, 11, "TextBoxPropertyBar"));
    }

    private static (
        Button Color,
        Line TransparentMark,
        TextBox FontSize,
        Button Bold,
        Button Italic,
        Button Underline,
        Button AlignLeft,
        Button AlignCenter,
        Button AlignRight) TypewriterControls(TypewriterPropertyBar bar)
    {
        return (
            Required<Button>(bar, "ColorSwatch"),
            Required<Line>(bar, "ColorSwatchTransparentMark"),
            Required<TextBox>(bar, "FontSizeBox"),
            Required<Button>(bar, "BoldButton"),
            Required<Button>(bar, "ItalicButton"),
            Required<Button>(bar, "UnderlineButton"),
            Required<Button>(bar, "AlignLeftButton"),
            Required<Button>(bar, "AlignCenterButton"),
            Required<Button>(bar, "AlignRightButton"));
    }

    private static T LabeledControl<T>(StackPanel panel, int group, string name)
        where T : class
    {
        if (panel.Children[group] is not StackPanel item || item.Children.Count < 2 || item.Children[1] is not T control)
        {
            throw new InvalidOperationException(name);
        }

        return control;
    }

    private static Button AlignButton(StackPanel panel, int group, int button, string name)
    {
        var row = LabeledControl<StackPanel>(panel, group, name);
        if (row.Children.Count != 3 || row.Children[button] is not Button control)
        {
            throw new InvalidOperationException(name);
        }

        return control;
    }
}
