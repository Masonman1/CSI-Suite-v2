using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

public partial class RenderModeBar : UserControl
{
    private bool _cad;
    private double _dpi = BitmapDpi.Default;

    public RenderModeBar()
    {
        InitializeComponent();
        ShowDpi();
        ApplyMode();
    }

    internal event EventHandler? Changed;

    internal event EventHandler? DpiChanged;

    internal bool Cad => _cad;

    internal double Dpi => _dpi;

    internal string ModeLabel => RenderModeButton.Content as string ?? string.Empty;

    internal bool SpinnerVisible => BitmapDpiSpinner.Visibility == Visibility.Visible;

    internal Brush ModeBackground => RenderModeButton.Background;

    internal void Toggle()
    {
        _cad = !_cad;
        ApplyMode();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void SetSpinnerVisible(bool visible)
    {
        BitmapDpiSpinner.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        ShowDpi();
    }

    internal void SetDpi(double dpi)
    {
        var next = BitmapDpi.Clamp(dpi);
        if (next == _dpi)
        {
            ShowDpi();
            return;
        }

        _dpi = next;
        ShowDpi();
        if (SpinnerVisible)
        {
            DpiChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        Toggle();
    }

    private void OnDpiUp(object sender, RoutedEventArgs e)
    {
        SetDpi(BitmapDpi.StepBy(_dpi, 1));
    }

    private void OnDpiDown(object sender, RoutedEventArgs e)
    {
        SetDpi(BitmapDpi.StepBy(_dpi, -1));
    }

    private void OnDpiBox(object sender, RoutedEventArgs e)
    {
        ApplyDpiBox();
    }

    private void OnDpiBoxKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        ApplyDpiBox();
        e.Handled = true;
    }

    private void ApplyDpiBox()
    {
        if (!InvariantNumber.TryRead(BitmapDpiBox.Text, out var entered))
        {
            ShowDpi();
            return;
        }

        SetDpi(entered);
    }

    private void ApplyMode()
    {
        RenderModeButton.Content = _cad ? "CAD" : "LTR";
        RenderModeButton.Background = (Brush)FindResource(_cad ? "App.CadMode" : "App.ToolBackground");
        ShowDpi();
    }

    private void ShowDpi()
    {
        BitmapDpiBox.Text = _dpi.ToString("0", CultureInfo.InvariantCulture);
    }
}
