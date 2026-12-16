using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

public sealed partial class MarkupPropertyBar : UserControl
{
    public const double ThicknessMinimum = 0.1;
    public const double ThicknessMaximum = 100;
    public const double ChannelMaximum = 255;
    public static readonly double OpacityMinimum = MarkupPropertySurface.OpacityMinimum;
    public static readonly double OpacityMaximum = MarkupPropertySurface.OpacityMaximum;

    public static readonly DependencyProperty SurfaceProperty = DependencyProperty.Register(
        nameof(Surface),
        typeof(MarkupPropertySurface),
        typeof(MarkupPropertyBar),
        new PropertyMetadata(null));

    private bool _channels;

    public MarkupPropertyBar()
    {
        InitializeComponent();
    }

    public MarkupPropertySurface? Surface
    {
        get => (MarkupPropertySurface?)GetValue(SurfaceProperty);
        set => SetValue(SurfaceProperty, value);
    }

    private void OnSwatchClick(object sender, RoutedEventArgs e)
    {
        if (Surface is null)
        {
            return;
        }

        _channels = false;
        RedChannel.Value = Surface.Color.R;
        GreenChannel.Value = Surface.Color.G;
        BlueChannel.Value = Surface.Color.B;
        _channels = true;
        Picker.IsOpen = true;
    }

    private void OnChannelChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_channels || Surface is null)
        {
            return;
        }

        Surface.Color = Color.FromRgb(Channel(RedChannel.Value), Channel(GreenChannel.Value), Channel(BlueChannel.Value));
    }

    private static byte Channel(double value)
    {
        return (byte)Math.Clamp(Math.Round(value), 0, ChannelMaximum);
    }
}
