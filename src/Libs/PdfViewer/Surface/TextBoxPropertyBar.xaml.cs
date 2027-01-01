using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.Surface;

public partial class TextBoxPropertyBar : UserControl
{
    private readonly Brush _textColorBorder;
    private readonly Brush _borderColorBorder;
    private readonly Brush _fillColorBorder;
    private Action? _textColorClicked;
    private Action? _fontSizeLostFocus;
    private Action? _boldClicked;
    private Action? _italicClicked;
    private Action? _underlineClicked;
    private Action<HorizontalAlignment?>? _alignClicked;
    private Action? _verticalAlignmentChanged;
    private Action? _borderColorClicked;
    private Action? _borderThicknessLostFocus;
    private Action? _fillColorClicked;
    private Action? _fillOpacityLostFocus;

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

    [SuppressMessage("NDepend", "ND1004:AvoidMethodsWithTooManyParameters", Justification = "distinct injected property-change callbacks.")]
    internal void Attach(
        Action textColorClicked,
        Action fontSizeLostFocus,
        Action boldClicked,
        Action italicClicked,
        Action underlineClicked,
        Action<HorizontalAlignment?> alignClicked,
        Action verticalAlignmentChanged,
        Action borderColorClicked,
        Action borderThicknessLostFocus,
        Action fillColorClicked,
        Action fillOpacityLostFocus)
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

    internal bool DisplaysTextColor(Color color)
    {
        return PropertyBarColor.Matches(TextColorSwatch, TextColorSwatchTransparentMark, color);
    }

    internal bool DisplaysBorderColor(Color color)
    {
        return PropertyBarColor.Matches(BorderColorSwatch, BorderColorSwatchTransparentMark, color);
    }

    internal bool DisplaysFontSize(double fontSize)
    {
        return FontSizeBox.Text == InvariantNumber.Text(fontSize);
    }

    internal bool DisplaysVertical(VerticalAlignment vertical)
    {
        return TryReadVertical(out var shown) && shown == vertical;
    }

    internal bool DisplaysFill(Color fill, double opacity)
    {
        return PropertyBarColor.Matches(FillColorSwatch, FillColorSwatchTransparentMark, fill)
            && FillOpacityBox.Text == InvariantNumber.Text(opacity);
    }

    internal bool DisplaysBorderThickness(double thickness)
    {
        return BorderThicknessBox.Text == InvariantNumber.Text(thickness);
    }

    internal void OpenTextColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(TextColorSwatch, TextColorSwatchTransparentMark, _textColorBorder, current, picked);
    }

    internal void OpenBorderColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(BorderColorSwatch, BorderColorSwatchTransparentMark, _borderColorBorder, current, picked);
    }

    internal void OpenFillColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(FillColorSwatch, FillColorSwatchTransparentMark, _fillColorBorder, current, picked);
    }

    internal bool TryReadVertical(out VerticalAlignment vertical)
    {
        return PropertyComboAlignment.TryRead(VerticalAlignmentBox, out vertical);
    }

    private void OnTextColor(object sender, RoutedEventArgs e)
    {
        _textColorClicked?.Invoke();
    }

    private void OnFontSize(object sender, RoutedEventArgs e)
    {
        _fontSizeLostFocus?.Invoke();
    }

    private void OnBold(object sender, RoutedEventArgs e)
    {
        _boldClicked?.Invoke();
    }

    private void OnItalic(object sender, RoutedEventArgs e)
    {
        _italicClicked?.Invoke();
    }

    private void OnUnderline(object sender, RoutedEventArgs e)
    {
        _underlineClicked?.Invoke();
    }

    private void OnAlign(object sender, RoutedEventArgs e)
    {
        _alignClicked?.Invoke(PropertyBarAlign.Read(sender, AlignLeftButton, AlignCenterButton, AlignRightButton));
    }

    private void OnVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        _verticalAlignmentChanged?.Invoke();
    }

    private void OnBorderColor(object sender, RoutedEventArgs e)
    {
        _borderColorClicked?.Invoke();
    }

    private void OnBorderThickness(object sender, RoutedEventArgs e)
    {
        _borderThicknessLostFocus?.Invoke();
    }

    private void OnFillColor(object sender, RoutedEventArgs e)
    {
        _fillColorClicked?.Invoke();
    }

    private void OnFillOpacity(object sender, RoutedEventArgs e)
    {
        _fillOpacityLostFocus?.Invoke();
    }
}
