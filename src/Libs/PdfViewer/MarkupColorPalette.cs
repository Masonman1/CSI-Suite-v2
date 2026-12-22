using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Syncfusion.Licensing;
using Syncfusion.Windows.Tools.Controls;

namespace PdfViewer;

internal static class MarkupColorPalette
{
    private static Popup? _open;

    public static void Open(FrameworkElement target, Color current, Func<Color, Task> picked)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(picked);
        RegisterLicense();
        CloseOpen();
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
        _open = popup;
        popup.IsOpen = true;

        async void OnSelected(object? sender, SelectedBrushChangedEventArgs e)
        {
            popup.IsOpen = false;
            await picked(e.NewColor);
        }

        void OnClosed(object? sender, EventArgs e)
        {
            palette.SelectedBrushChanged -= OnSelected;
            popup.Closed -= OnClosed;
            palette.Dispose();
            if (ReferenceEquals(_open, popup))
            {
                _open = null;
            }
        }
    }

    private static void CloseOpen()
    {
        if (_open is null)
        {
            return;
        }

        _open.IsOpen = false;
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
