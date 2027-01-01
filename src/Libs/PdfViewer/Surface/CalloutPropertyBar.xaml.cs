using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer.Surface;

public partial class CalloutPropertyBar : UserControl
{
    private readonly Brush _calloutTextColorBorder;
    private readonly Brush _calloutBorderColorBorder;
    private readonly Brush _calloutFillColorBorder;
    private Action? _calloutTextColorClicked;
    private Action? _calloutFontSizeLostFocus;
    private Action? _calloutBoldClicked;
    private Action? _calloutItalicClicked;
    private Action? _calloutUnderlineClicked;
    private Action<HorizontalAlignment?>? _calloutAlignClicked;
    private Action? _calloutVerticalAlignmentChanged;
    private Action? _calloutBorderColorClicked;
    private Action? _calloutBorderThicknessLostFocus;
    private Action? _calloutFillColorClicked;
    private Action? _calloutFillOpacityLostFocus;

    public CalloutPropertyBar()
    {
        InitializeComponent();
        _calloutTextColorBorder = TextColorSwatch.BorderBrush;
        _calloutBorderColorBorder = BorderColorSwatch.BorderBrush;
        _calloutFillColorBorder = FillColorSwatch.BorderBrush;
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
        _calloutTextColorClicked = textColorClicked;
        _calloutFontSizeLostFocus = fontSizeLostFocus;
        _calloutBoldClicked = boldClicked;
        _calloutItalicClicked = italicClicked;
        _calloutUnderlineClicked = underlineClicked;
        _calloutAlignClicked = alignClicked;
        _calloutVerticalAlignmentChanged = verticalAlignmentChanged;
        _calloutBorderColorClicked = borderColorClicked;
        _calloutBorderThicknessLostFocus = borderThicknessLostFocus;
        _calloutFillColorClicked = fillColorClicked;
        _calloutFillOpacityLostFocus = fillOpacityLostFocus;
        TextColorSwatch.Click += OnCalloutTextColor;
        FontSizeBox.LostFocus += OnCalloutFontSize;
        BoldButton.Click += OnCalloutBold;
        ItalicButton.Click += OnCalloutItalic;
        UnderlineButton.Click += OnCalloutUnderline;
        AlignLeftButton.Click += OnCalloutAlign;
        AlignCenterButton.Click += OnCalloutAlign;
        AlignRightButton.Click += OnCalloutAlign;
        VerticalAlignmentBox.SelectionChanged += OnCalloutVerticalAlignment;
        BorderColorSwatch.Click += OnCalloutBorderColor;
        BorderThicknessBox.LostFocus += OnCalloutBorderThickness;
        FillColorSwatch.Click += OnCalloutFillColor;
        FillOpacityBox.LostFocus += OnCalloutFillOpacity;
    }

    internal void ShowTextColor(Color color)
    {
        PropertyBarColor.Show(TextColorSwatch, TextColorSwatchTransparentMark, _calloutTextColorBorder, color);
    }

    internal void ShowBorderColor(Color color)
    {
        PropertyBarColor.Show(BorderColorSwatch, BorderColorSwatchTransparentMark, _calloutBorderColorBorder, color);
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
        PropertyBarColor.Show(FillColorSwatch, FillColorSwatchTransparentMark, _calloutFillColorBorder, fill);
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
        PropertyBarColor.Open(TextColorSwatch, TextColorSwatchTransparentMark, _calloutTextColorBorder, current, picked);
    }

    internal void OpenBorderColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(BorderColorSwatch, BorderColorSwatchTransparentMark, _calloutBorderColorBorder, current, picked);
    }

    internal void OpenFillColor(Color current, Action<Color> picked)
    {
        PropertyBarColor.Open(FillColorSwatch, FillColorSwatchTransparentMark, _calloutFillColorBorder, current, picked);
    }

    internal bool TryReadVertical(out VerticalAlignment vertical)
    {
        return PropertyComboAlignment.TryRead(VerticalAlignmentBox, out vertical);
    }

    private void OnCalloutTextColor(object sender, RoutedEventArgs e)
    {
        _calloutTextColorClicked?.Invoke();
    }

    private void OnCalloutFontSize(object sender, RoutedEventArgs e)
    {
        _calloutFontSizeLostFocus?.Invoke();
    }

    private void OnCalloutBold(object sender, RoutedEventArgs e)
    {
        _calloutBoldClicked?.Invoke();
    }

    private void OnCalloutItalic(object sender, RoutedEventArgs e)
    {
        _calloutItalicClicked?.Invoke();
    }

    private void OnCalloutUnderline(object sender, RoutedEventArgs e)
    {
        _calloutUnderlineClicked?.Invoke();
    }

    private void OnCalloutAlign(object sender, RoutedEventArgs e)
    {
        _calloutAlignClicked?.Invoke(PropertyBarAlign.Read(sender, AlignLeftButton, AlignCenterButton, AlignRightButton));
    }

    private void OnCalloutVerticalAlignment(object sender, SelectionChangedEventArgs e)
    {
        if (e.RemovedItems.Count == 0)
        {
            return;
        }

        _calloutVerticalAlignmentChanged?.Invoke();
    }

    private void OnCalloutBorderColor(object sender, RoutedEventArgs e)
    {
        _calloutBorderColorClicked?.Invoke();
    }

    private void OnCalloutBorderThickness(object sender, RoutedEventArgs e)
    {
        _calloutBorderThicknessLostFocus?.Invoke();
    }

    private void OnCalloutFillColor(object sender, RoutedEventArgs e)
    {
        _calloutFillColorClicked?.Invoke();
    }

    private void OnCalloutFillOpacity(object sender, RoutedEventArgs e)
    {
        _calloutFillOpacityLostFocus?.Invoke();
    }
}
