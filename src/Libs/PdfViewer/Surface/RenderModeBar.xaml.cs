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
    private double _cadScale = CadRenderScale.Default;

    public RenderModeBar()
    {
        InitializeComponent();
        ShowScale();
        ApplyMode();
    }

    internal event EventHandler? Changed;

    internal bool Cad => _cad;

    internal double CadScale => _cadScale;

    internal double RenderScale => _cad ? _cadScale : CadRenderScale.Dip;

    internal string ModeLabel => RenderModeButton.Content as string ?? string.Empty;

    internal bool SpinnerVisible => CadScaleSpinner.Visibility == Visibility.Visible;

    internal Brush ModeBackground => RenderModeButton.Background;

    internal void Toggle()
    {
        _cad = !_cad;
        ApplyMode();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void SetCadScale(double scale)
    {
        var next = CadRenderScale.Clamp(scale);
        if (next == _cadScale)
        {
            ShowScale();
            return;
        }

        _cadScale = next;
        ShowScale();
        if (_cad)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        Toggle();
    }

    private void OnScaleUp(object sender, RoutedEventArgs e)
    {
        SetCadScale(CadRenderScale.StepBy(_cadScale, 1));
    }

    private void OnScaleDown(object sender, RoutedEventArgs e)
    {
        SetCadScale(CadRenderScale.StepBy(_cadScale, -1));
    }

    private void OnScaleBox(object sender, RoutedEventArgs e)
    {
        ApplyScaleBox();
    }

    private void OnScaleBoxKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        ApplyScaleBox();
        e.Handled = true;
    }

    private void ApplyScaleBox()
    {
        if (!InvariantNumber.TryRead(CadScaleBox.Text, out var entered))
        {
            ShowScale();
            return;
        }

        SetCadScale(entered);
    }

    private void ApplyMode()
    {
        RenderModeButton.Content = _cad ? "CAD" : "LTR";
        RenderModeButton.Background = (Brush)FindResource(_cad ? "App.CadMode" : "App.ToolBackground");
        CadScaleSpinner.Visibility = _cad ? Visibility.Visible : Visibility.Collapsed;
        ShowScale();
    }

    private void ShowScale()
    {
        CadScaleBox.Text = _cadScale.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
