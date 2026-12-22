using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer.Surface;

public partial class TextBoxPropertyBar : UserControl
{
    private readonly Brush _textColorBorder;
    private readonly Brush _borderColorBorder;
    private readonly Brush _fillColorBorder;
    private Action? _textColorClicked;
    private Func<Task>? _fontSizeLostFocus;
    private Func<Task>? _boldClicked;
    private Func<Task>? _italicClicked;
    private Func<Task>? _underlineClicked;
    private Func<HorizontalAlignment?, Task>? _alignClicked;
    private Func<Task>? _verticalAlignmentChanged;
    private Action? _borderColorClicked;
    private Func<Task>? _borderThicknessLostFocus;
    private Action? _fillColorClicked;
    private Func<Task>? _fillOpacityLostFocus;

    public TextBoxPropertyBar()
    {
        InitializeComponent();
        _textColorBorder = TextColorSwatch.BorderBrush;
        _borderColorBorder = BorderColorSwatch.BorderBrush;
        _fillColorBorder = FillColorSwatch.BorderBrush;
        PropertyNumericEnter.Attach(FontSizeBox);
        PropertyTextSelect.Attach(FontSizeBox);
        PropertyNumericEnter.Attach(BorderThicknessBox);
        PropertyTextSelect.Attach(BorderThicknessBox);
        PropertyNumericEnter.Attach(FillOpacityBox);
        PropertyTextSelect.Attach(FillOpacityBox);
    }

    internal string FontSizeText => FontSizeBox.Text;

    internal string BorderThicknessText => BorderThicknessBox.Text;

    internal string FillOpacityText => FillOpacityBox.Text;

    internal void Attach(
        Action textColorClicked,
        Func<Task> fontSizeLostFocus,
        Func<Task> boldClicked,
        Func<Task> italicClicked,
        Func<Task> underlineClicked,
        Func<HorizontalAlignment?, Task> alignClicked,
        Func<Task> verticalAlignmentChanged,
        Action borderColorClicked,
        Func<Task> borderThicknessLostFocus,
        Action fillColorClicked,
        Func<Task> fillOpacityLostFocus)
    {
        ArgumentNullException.ThrowIfNull(textColorClicked);
        ArgumentNullException.ThrowIfNull(fontSizeLostFocus);
        ArgumentNullException.ThrowIfNull(boldClicked);
        ArgumentNullException.ThrowIfNull(italicClicked);
        ArgumentNullException.ThrowIfNull(underlineClicked);
        ArgumentNullException.ThrowIfNull(alignClicked);
        ArgumentNullException.ThrowIfNull(verticalAlignmentChanged);
        ArgumentNullException.ThrowIfNull(borderColorClicked);
        ArgumentNullException.ThrowIfNull(borderThicknessLostFocus);
        ArgumentNullException.ThrowIfNull(fillColorClicked);
        ArgumentNullException.ThrowIfNull(fillOpacityLostFocus);
        _textColorClicked = textColorClicked;
        _fontSizeLostFocus = fontSizeLostFocus;
        _boldClicked = boldClicked;
        _italicClicked = italicClicked;
        _underlineClicked = underlineClicked;
        _alignClicked = alignClicked;
        _verticalAlignmentChanged = verticalAlignmentChanged;
        _borderColorClicked = borderColorClicked;
        _borderThicknessLostFocus = borderThicknessLostFocus;
        _fillColorClicked = fillColorClicked;
        _fillOpacityLostFocus = fillOpacityLostFocus;
        TextColorSwatch.Click += OnTextColor;
        FontSizeBox.LostFocus += OnFontSize;
        BoldButton.Click += OnBold;
        ItalicButton.Click += OnItalic;
        UnderlineButton.Click += OnUnderline;
        AlignLeftButton.Click += OnAlign;
        AlignCenterButton.Click += OnAlign;
        AlignRightButton.Click += OnAlign;
        VerticalAlignmentBox.SelectionChanged += OnVerticalAlignment;
        BorderColorSwatch.Click += OnBorderColor;
        BorderThicknessBox.LostFocus += OnBorderThickness;
        FillColorSwatch.Click += OnFillColor;
        FillOpacityBox.LostFocus += OnFillOpacity;
    }

    internal void ShowTextColor(Color color)
    {
        PropertyBarColor.Show(TextColorSwatch, TextColorSwatchTransparentMark, _textColorBorder, color);
    }

    internal void ShowBorderColor(Color color)
    {
        PropertyBarColor.Show(BorderColorSwatch, BorderColorSwatchTransparentMark, _borderColorBorder, color);
    }

    internal void ShowFontSize(double fontSize)
    {
        FontSizeBox.Text = InvariantNumber.Text(fontSize);
    }

    internal void ShowVertical(VerticalAlignment vertical)
    {
        PropertyComboAlignment.Select(VerticalAlignmentBox, vertical.ToString());
    }

    internal void ShowFill(Color fill, double opacity)
    {
        PropertyBarColor.Show(FillColorSwatch, FillColorSwatchTransparentMark, _fillColorBorder, fill);
        FillOpacityBox.Text = InvariantNumber.Text(opacity);
    }

    internal void ShowBorderThickness(double thickness)
    {
        BorderThicknessBox.Text = InvariantNumber.Text(thickness);
    }

    internal void OpenTextColor(Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);
        MarkupColorPalette.Open(TextColorSwatch, current, chosen =>
        {
            ShowTextColor(chosen);
            picked(chosen);
        });
    }

    internal void OpenBorderColor(Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);
        MarkupColorPalette.Open(BorderColorSwatch, current, chosen =>
        {
            ShowBorderColor(chosen);
            picked(chosen);
        });
    }

    internal void OpenFillColor(Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);
        MarkupColorPalette.Open(FillColorSwatch, current, chosen =>
        {
            ShowFillColor(chosen);
            picked(chosen);
        });
    }

    internal bool TryReadVertical(out VerticalAlignment vertical)
    {
        return PropertyComboAlignment.TryRead(VerticalAlignmentBox, out vertical);
    }

    private void ShowFillColor(Color color)
    {
        PropertyBarColor.Show(FillColorSwatch, FillColorSwatchTransparentMark, _fillColorBorder, color);
    }

    private void OnTextColor(object sender, RoutedEventArgs e)
    {
        _textColorClicked?.Invoke();
    }

    private async void OnFontSize(object sender, RoutedEventArgs e)
    {
        if (_fontSizeLostFocus is not null)
        {
            await _fontSizeLostFocus();
        }
    }

    private async void OnBold(object sender, RoutedEventArgs e)
    {
        if (_boldClicked is not null)
        {
            await _boldClicked();
        }
    }

    private async void OnItalic(object sender, RoutedEventArgs e)
    {
        if (_italicClicked is not null)
        {
            await _italicClicked();
        }
    }

    private async void OnUnderline(object sender, RoutedEventArgs e)
    {
        if (_underlineClicked is not null)
        {
            await _underlineClicked();
        }
    }

    private async void OnAlign(object sender, RoutedEventArgs e)
    {
        if (_alignClicked is not null)
        {
            await _alignClicked(PropertyBarAlign.Read(sender, AlignLeftButton, AlignCenterButton, AlignRightButton));
        }
    }

    private async void OnVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        if (_verticalAlignmentChanged is not null)
        {
            await _verticalAlignmentChanged();
        }
    }

    private void OnBorderColor(object sender, RoutedEventArgs e)
    {
        _borderColorClicked?.Invoke();
    }

    private async void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        if (_borderThicknessLostFocus is not null)
        {
            await _borderThicknessLostFocus();
        }
    }

    private void OnFillColor(object sender, RoutedEventArgs e)
    {
        _fillColorClicked?.Invoke();
    }

    private async void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        if (_fillOpacityLostFocus is not null)
        {
            await _fillOpacityLostFocus();
        }
    }
}
