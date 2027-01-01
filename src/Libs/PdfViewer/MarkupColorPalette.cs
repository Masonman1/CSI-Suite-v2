using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Syncfusion.Licensing;
using Syncfusion.Windows.Tools.Controls;

namespace PdfViewer;

internal static class MarkupColorPalette
{
    private static readonly DependencyProperty OpenPopupProperty = DependencyProperty.RegisterAttached(
        "OpenPopup",
        typeof(Popup),
        typeof(MarkupColorPalette),
        new PropertyMetadata(null));

    public static void Open(FrameworkElement target, Color current, Action<Color> picked)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(picked);
        RegisterLicense();
        var window = Window.GetWindow(target);
        CloseOpen(window);
        var palette = new ColorPickerPalette
        {
            Name = "ColorPickerPalette",
            Mode = PickerMode.Palette,
            NoColorVisibility = Visibility.Visible,
            Color = current,
        };
        var popup = new Popup
        {
            PlacementTarget = target,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            Child = palette,
        };
        palette.SelectedBrushChanged += OnSelected;
        popup.Closed += OnClosed;
        window?.SetValue(OpenPopupProperty, popup);
        popup.IsOpen = true;

        void OnSelected(object? sender, SelectedBrushChangedEventArgs e)
        {
            popup.IsOpen = false;
            picked(e.NewColor);
        }

        void OnClosed(object? sender, EventArgs e)
        {
            palette.SelectedBrushChanged -= OnSelected;
            popup.Closed -= OnClosed;
            palette.Dispose();
            if (window is not null && ReferenceEquals(window.GetValue(OpenPopupProperty), popup))
            {
                window.ClearValue(OpenPopupProperty);
            }
        }
    }

    private static void CloseOpen(Window? window)
    {
        if (window?.GetValue(OpenPopupProperty) is Popup open)
        {
            open.IsOpen = false;
        }
    }

    private static void RegisterLicense()
    {
        var key = Environment.GetEnvironmentVariable("SYNCFUSION_LICENSE_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        SyncfusionLicenseProvider.RegisterLicense(key);
    }
}
