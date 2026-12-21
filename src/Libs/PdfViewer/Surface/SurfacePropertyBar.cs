using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal sealed class SurfacePropertyBar
{
    private readonly SurfacePropertyCommit _commit;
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
    private readonly StackPanel _textColorProperties;
    private readonly Button _colorButton;
    private readonly Button _highlightColorButton;
    private readonly Button _textColorButton;
    private readonly Button _fillColorButton;
    private readonly Button _borderColorButton;
    private readonly Button _calloutTextButton;
    private readonly TextBox _thicknessBox;
    private readonly TextBox _highlightOpacityBox;
    private readonly TextBox _fontSizeBox;
    private readonly TextBox _fillOpacityBox;
    private readonly TextBox _scallopBox;
    private readonly TextBox _borderThicknessBox;
    private readonly ToggleButton _boldButton;
    private readonly ToggleButton _italicButton;
    private readonly ToggleButton _underlineButton;
    private readonly ComboBox _horizontalAlignmentBox;
    private readonly ComboBox _verticalAlignmentBox;
    private bool _refreshing;

    public SurfacePropertyBar(
        FrameworkElement root,
        SurfacePropertyCommit commit,
        Func<Func<Task>, Task> persist,
        Func<PageSurface?> page,
        Func<SurfaceToolDefaults?> active)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(persist);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(active);
        _commit = commit;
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
        _textColorProperties = Required<StackPanel>(root, "TextColorProperties");
        _colorButton = Required<Button>(root, "ColorButton");
        _highlightColorButton = Required<Button>(root, "HighlightColorButton");
        _textColorButton = Required<Button>(root, "TextColorButton");
        _fillColorButton = Required<Button>(root, "FillColorButton");
        _borderColorButton = Required<Button>(root, "BorderColorButton");
        _calloutTextButton = Required<Button>(root, "CalloutTextButton");
        _thicknessBox = Required<TextBox>(root, "ThicknessBox");
        _highlightOpacityBox = Required<TextBox>(root, "HighlightOpacityBox");
        _fontSizeBox = Required<TextBox>(root, "FontSizeBox");
        _fillOpacityBox = Required<TextBox>(root, "FillOpacityBox");
        _scallopBox = Required<TextBox>(root, "ScallopBox");
        _borderThicknessBox = Required<TextBox>(root, "BorderThicknessBox");
        _boldButton = Required<ToggleButton>(root, "BoldButton");
        _italicButton = Required<ToggleButton>(root, "ItalicButton");
        _underlineButton = Required<ToggleButton>(root, "UnderlineButton");
        _horizontalAlignmentBox = Required<ComboBox>(root, "HorizontalAlignmentBox");
        _verticalAlignmentBox = Required<ComboBox>(root, "VerticalAlignmentBox");
        _colorButton.Click += OnColor;
        _highlightColorButton.Click += OnHighlightColor;
        _textColorButton.Click += OnTextColor;
        _fillColorButton.Click += OnFillColor;
        _borderColorButton.Click += OnBorderColor;
        _calloutTextButton.Click += OnCalloutTextColor;
        _thicknessBox.LostFocus += OnThickness;
        _highlightOpacityBox.LostFocus += OnHighlightOpacity;
        _fontSizeBox.LostFocus += OnFontSize;
        _fillOpacityBox.LostFocus += OnFillOpacity;
        _scallopBox.LostFocus += OnScallop;
        _borderThicknessBox.LostFocus += OnBorderThickness;
        _boldButton.Click += OnBold;
        _italicButton.Click += OnItalic;
        _underlineButton.Click += OnUnderline;
        _horizontalAlignmentBox.SelectionChanged += OnAlignment;
        _verticalAlignmentBox.SelectionChanged += OnAlignment;
    }

    public void Show()
    {
        _refreshing = true;
        try
        {
            HidePropertyPanels();
            if (TryViewHighlight(out var highlightColor, out var highlightOpacity))
            {
                _highlightProperties.Visibility = Visibility.Visible;
                _highlightColorButton.Background = new SolidColorBrush(highlightColor);
                _highlightOpacityBox.Text = InvariantNumber.Text(highlightOpacity);
                return;
            }

            if (TryViewCallout(out var calloutSize, out var callout))
            {
                _textProperties.Visibility = Visibility.Visible;
                _textColorProperties.Visibility = Visibility.Collapsed;
                _calloutProperties.Visibility = Visibility.Visible;
                _fillProperties.Visibility = Visibility.Visible;
                _borderThicknessProperties.Visibility = Visibility.Visible;
                _textStyleProperties.Visibility = Visibility.Visible;
                _fontSizeBox.Text = InvariantNumber.Text(calloutSize);
                _borderColorButton.Background = new SolidColorBrush(callout.Border);
                _calloutTextButton.Background = new SolidColorBrush(callout.Text);
                _fillColorButton.Background = new SolidColorBrush(callout.Fill);
                _fillOpacityBox.Text = InvariantNumber.Text(callout.FillOpacity);
                _borderThicknessBox.Text = InvariantNumber.Text(callout.Thickness);
                ShowTextStyle();
                return;
            }

            _textColorProperties.Visibility = Visibility.Visible;
            if (TryViewText(out var fontSize, out var textColor))
            {
                _textProperties.Visibility = Visibility.Visible;
                _textColorButton.Background = new SolidColorBrush(textColor);
                _fontSizeBox.Text = InvariantNumber.Text(fontSize);
                _textStyleProperties.Visibility = Visibility.Visible;
                ShowTextStyle();
                if (TryViewFill(out var textFill, out var textFillOpacity))
                {
                    _fillProperties.Visibility = Visibility.Visible;
                    _fillColorButton.Background = new SolidColorBrush(textFill);
                    _fillOpacityBox.Text = InvariantNumber.Text(textFillOpacity);
                }

                if (TryViewBorderThickness(out var textThickness))
                {
                    _borderThicknessProperties.Visibility = Visibility.Visible;
                    _borderThicknessBox.Text = InvariantNumber.Text(textThickness);
                }

                return;
            }

            if (!TryViewStroke(out var color, out var thickness))
            {
                return;
            }

            _strokeProperties.Visibility = Visibility.Visible;
            _colorButton.Background = new SolidColorBrush(color);
            _thicknessBox.Text = InvariantNumber.Text(thickness);
            if (TryViewFill(out var fill, out var fillOpacity))
            {
                _fillProperties.Visibility = Visibility.Visible;
                _fillColorButton.Background = new SolidColorBrush(fill);
                _fillOpacityBox.Text = InvariantNumber.Text(fillOpacity);
            }

            if (TryViewScallop(out var scallop))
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
        if (_refreshing || !TryViewHighlight(out var color, out _))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await PersistAsync(() => _commit.HighlightAsync(_page(), _active(), MarkupColorDialog.Read(dialog)));
    }

    private async void OnColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewStroke(out var color, out _))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        var chosen = MarkupColorDialog.Read(dialog);
        if (!TryViewStroke(out _, out var thickness))
        {
            return;
        }

        await PersistAsync(() => _commit.StrokeAsync(_page(), _active(), chosen, thickness));
    }

    private async void OnTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewText(out var fontSize, out var color))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(color);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await PersistAsync(() => _commit.TextAsync(_page(), _active(), fontSize, MarkupColorDialog.Read(dialog)));
    }

    private async void OnBorderColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Border);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await PersistAsync(() => _commit.CalloutAsync(_page(), _active(), callout.WithBorder(MarkupColorDialog.Read(dialog))));
    }

    private async void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewCallout(out _, out var callout))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(callout.Text);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await PersistAsync(() => _commit.CalloutAsync(_page(), _active(), callout.WithText(MarkupColorDialog.Read(dialog))));
    }

    private async void OnFillColor(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewFill(out var fill, out var opacity))
        {
            return;
        }

        using var dialog = MarkupColorDialog.Create(fill);
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        await PersistAsync(() => _commit.FillAsync(_page(), _active(), MarkupColorDialog.Read(dialog), opacity));
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewFill(out var fill, out var opacity))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_fillOpacityBox.Text, out var entered) || !SurfaceCallout.IsOpacity(entered))
        {
            Show();
            return;
        }

        if (entered == opacity)
        {
            return;
        }

        await PersistAsync(() => _commit.FillAsync(_page(), _active(), fill, entered));
    }

    private async void OnScallop(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewScallop(out var scallop))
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

        await PersistAsync(() => _commit.ScallopAsync(_page(), _active(), entered));
    }

    private async void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewBorderThickness(out var thickness))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_borderThicknessBox.Text, out var entered) || !SurfaceStroke.IsThickness(entered))
        {
            Show();
            return;
        }

        if (entered == thickness)
        {
            return;
        }

        await PersistAsync(() => _commit.BorderThicknessAsync(_page(), _active(), entered));
    }

    private async void OnHighlightOpacity(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewHighlight(out _, out var opacity))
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

        await PersistAsync(() => _commit.HighlightOpacityAsync(_page(), _active(), entered));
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
        if (_refreshing || !TryViewText(out var fontSize, out var color))
        {
            return;
        }

        if (!InvariantNumber.TryRead(_fontSizeBox.Text, out var entered) || !SurfaceText.IsFontSize(entered))
        {
            Show();
            return;
        }

        if (entered == fontSize)
        {
            return;
        }

        await PersistAsync(() => _commit.TextAsync(_page(), _active(), entered, color));
    }

    private async void OnThickness(object sender, RoutedEventArgs e)
    {
        if (_refreshing || !TryViewStroke(out var color, out var thickness))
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

        await PersistAsync(() => _commit.StrokeAsync(_page(), _active(), color, entered));
    }

    private async Task CommitTextStyleAsync()
    {
        if (_refreshing || !TryViewTextStyle(out var bold, out var italic, out var underline, out var horizontal, out var vertical))
        {
            return;
        }

        var nextBold = _boldButton.IsChecked == true;
        var nextItalic = _italicButton.IsChecked == true;
        var nextUnderline = _underlineButton.IsChecked == true;
        if (!TryReadAlignment(_horizontalAlignmentBox, out HorizontalAlignment nextHorizontal))
        {
            nextHorizontal = horizontal;
        }

        if (!TryReadAlignment(_verticalAlignmentBox, out VerticalAlignment nextVertical))
        {
            nextVertical = vertical;
        }

        if (nextBold == bold
            && nextItalic == italic
            && nextUnderline == underline
            && nextHorizontal == horizontal
            && nextVertical == vertical)
        {
            return;
        }

        await PersistAsync(() => _commit.TextStyleAsync(
            _page(),
            _active(),
            nextBold,
            nextItalic,
            nextUnderline,
            nextHorizontal,
            nextVertical));
    }

    private async Task PersistAsync(Func<Task> work)
    {
        await _persist(work);
        Show();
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
        _textColorProperties.Visibility = Visibility.Visible;
    }

    private void ShowTextStyle()
    {
        if (!TryViewTextStyle(out var bold, out var italic, out var underline, out var horizontal, out var vertical))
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

    private bool TryViewHighlight(out Color color, out double opacity)
    {
        color = default;
        opacity = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not HighlightMarkup highlight)
            {
                return false;
            }

            color = highlight.Color;
            opacity = highlight.Opacity;
            return true;
        }

        if (_active() is not SurfaceToolDefaults defaults || !defaults.ShowsHighlight)
        {
            return false;
        }

        if (_page() is PageSurface page)
        {
            return page.TryDisplayedHighlight(defaults, out color, out opacity);
        }

        color = defaults.Color;
        opacity = defaults.HighlightOpacity;
        return true;
    }

    private bool TryViewFill(out Color fill, out double opacity)
    {
        fill = default;
        opacity = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is RectangleMarkup or CloudMarkup)
            {
                var stroke = (StrokeMarkup)selected;
                fill = stroke.Fill;
                opacity = stroke.FillOpacity;
                return true;
            }

            if (selected is TextBoxMarkup box)
            {
                fill = box.Fill;
                opacity = box.FillOpacity;
                return true;
            }

            if (selected is Surface.CalloutMarkup callout)
            {
                fill = callout.FillColor;
                opacity = callout.FillOpacity;
                return true;
            }

            return false;
        }

        if (_active() is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind is SurfaceToolKind.Rectangle or SurfaceToolKind.Cloud)
        {
            fill = defaults.Stroke.Fill;
            opacity = defaults.Stroke.FillOpacity;
            return true;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            fill = defaults.Text.Fill;
            opacity = defaults.Text.FillOpacity;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            fill = defaults.Callout.Fill;
            opacity = defaults.Callout.FillOpacity;
            return true;
        }

        return false;
    }

    private bool TryViewScallop(out double scallop)
    {
        scallop = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not CloudMarkup cloud)
            {
                return false;
            }

            scallop = cloud.Scallop;
            return true;
        }

        if (_active() is not SurfaceToolDefaults defaults || defaults.Kind != SurfaceToolKind.Cloud)
        {
            return false;
        }

        scallop = defaults.Stroke.Scallop;
        return true;
    }

    private bool TryViewBorderThickness(out double thickness)
    {
        thickness = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                thickness = box.Thickness;
                return true;
            }

            if (selected is Surface.CalloutMarkup callout)
            {
                thickness = callout.Thickness;
                return true;
            }

            return false;
        }

        if (_active() is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (defaults.Kind == SurfaceToolKind.TextBox)
        {
            thickness = defaults.Text.Thickness;
            return true;
        }

        if (defaults.ShowsCallout)
        {
            thickness = defaults.Callout.Thickness;
            return true;
        }

        return false;
    }

    private bool TryViewTextStyle(
        out bool bold,
        out bool italic,
        out bool underline,
        out HorizontalAlignment horizontal,
        out VerticalAlignment vertical)
    {
        bold = false;
        italic = false;
        underline = false;
        horizontal = SurfaceText.FallbackHorizontalAlignment;
        vertical = SurfaceText.FallbackVerticalAlignment;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is TextBoxMarkup box)
            {
                bold = box.Bold;
                italic = box.Italic;
                underline = box.Underline;
                horizontal = box.HorizontalAlignment;
                vertical = box.VerticalAlignment;
                return true;
            }

            if (selected is TypewriterMarkup typewriter)
            {
                bold = typewriter.Content.Bold;
                italic = typewriter.Content.Italic;
                underline = typewriter.Content.Underline;
                horizontal = typewriter.Content.HorizontalAlignment;
                vertical = typewriter.Content.VerticalAlignment;
                return true;
            }

            if (selected is Surface.CalloutMarkup callout)
            {
                bold = callout.Content.Bold;
                italic = callout.Content.Italic;
                underline = callout.Content.Underline;
                horizontal = callout.Content.HorizontalAlignment;
                vertical = callout.Content.VerticalAlignment;
                return true;
            }

            return false;
        }

        if (_active() is not SurfaceToolDefaults defaults || !defaults.ShowsText)
        {
            return false;
        }

        bold = defaults.Text.Bold;
        italic = defaults.Text.Italic;
        underline = defaults.Text.Underline;
        horizontal = defaults.Text.HorizontalAlignment;
        vertical = defaults.Text.VerticalAlignment;
        return true;
    }

    private bool TryViewText(out double fontSize, out Color color)
    {
        fontSize = 0;
        color = default;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not ITextEdit text)
            {
                return false;
            }

            fontSize = text.FontSize;
            color = text.Color;
            return true;
        }

        if (_active() is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (_page() is PageSurface page)
        {
            return page.TryDisplayedText(defaults, out fontSize, out color);
        }

        if (!defaults.ShowsText)
        {
            return false;
        }

        fontSize = defaults.FontSize;
        color = defaults.Color;
        return true;
    }

    private bool TryViewCallout(out double fontSize, out SurfaceCallout callout)
    {
        fontSize = 0;
        callout = default;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not Surface.CalloutMarkup markup)
            {
                return false;
            }

            fontSize = markup.FontSize;
            callout = markup.Appearance;
            return true;
        }

        if (_active() is not SurfaceToolDefaults defaults || !defaults.ShowsCallout)
        {
            return false;
        }

        if (_page() is PageSurface page)
        {
            return page.TryDisplayedCallout(defaults, out fontSize, out callout);
        }

        fontSize = defaults.FontSize;
        callout = defaults.Callout;
        return true;
    }

    private bool TryViewStroke(out Color color, out double thickness)
    {
        color = default;
        thickness = 0;
        if (SelectedMarkup() is IMarkup selected)
        {
            if (selected is not StrokeMarkup markup)
            {
                return false;
            }

            color = markup.Color;
            thickness = markup.Thickness;
            return true;
        }

        if (_active() is not SurfaceToolDefaults defaults)
        {
            return false;
        }

        if (_page() is PageSurface page)
        {
            return page.TryDisplayedStroke(defaults, out color, out thickness);
        }

        if (!defaults.ShowsStroke)
        {
            return false;
        }

        color = defaults.Color;
        thickness = defaults.Thickness;
        return true;
    }

    private IMarkup? SelectedMarkup()
    {
        return _page()?.Selected;
    }

    private static T Required<T>(FrameworkElement root, string name)
        where T : class
    {
        return root.FindName(name) as T ?? throw new InvalidOperationException(name);
    }
}
