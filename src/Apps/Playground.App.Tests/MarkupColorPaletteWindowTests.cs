using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class MarkupColorPaletteWindowTests
{
    [Fact]
    public void Opening_a_color_palette_on_one_window_leaves_the_other_window_palette_open()
    {
        var firstStore = TempFiles.NewPath();
        var secondStore = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var first = DocumentPaneTabs.OpenHost(firstStore);
                var second = DocumentPaneTabs.OpenHost(secondStore);
                try
                {
                    OpenTypewriter(first);
                    OpenTypewriter(second);
                    var firstPalette = OpenPalette(first);
                    var secondPalette = OpenPalette(second);
                    Assert.NotSame(firstPalette, secondPalette);
                    Assert.Same(firstPalette, Palette(first));
                    Assert.Same(secondPalette, Palette(second));
                    Assert.True(PopupOf(firstPalette).IsOpen);
                    Assert.True(PopupOf(secondPalette).IsOpen);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(first.FindName("Fault")).Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(second.FindName("Fault")).Text);
                }
                finally
                {
                    first.Close();
                    second.Close();
                    ViewerTestHost.Await(first.PlacementSaved);
                    ViewerTestHost.Await(second.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(firstStore);
            TempFiles.Delete(secondStore);
        }
    }

    private static void OpenTypewriter(SurfaceHostWindow window)
    {
        WaitForSelect(window);
        Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var bar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
        ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
        window.UpdateLayout();
    }

    private static FrameworkElement OpenPalette(SurfaceHostWindow window)
    {
        var bar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
        Assert.IsType<Button>(bar.FindName("ColorSwatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        FrameworkElement? palette = null;
        ViewerTestHost.Until(() =>
        {
            palette = Palette(window);
            return palette is not null;
        });
        return Assert.IsType<FrameworkElement>(palette);
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static FrameworkElement? Palette(SurfaceHostWindow window)
    {
        foreach (PresentationSource source in PresentationSource.CurrentSources)
        {
            if (source.RootVisual is null)
            {
                continue;
            }

            var found = FindPalette(source.RootVisual);
            if (found is null)
            {
                continue;
            }

            if (ReferenceEquals(Owner(found), window) && PopupOf(found).IsOpen)
            {
                return found;
            }
        }

        return null;
    }

    private static FrameworkElement? FindPalette(DependencyObject root)
    {
        if (root is FrameworkElement element && element.Name == "ColorPickerPalette")
        {
            return element;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindPalette(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static Popup PopupOf(FrameworkElement palette)
    {
        for (DependencyObject? current = palette; current is not null; current = LogicalTreeHelper.GetParent(current) ?? VisualTreeHelper.GetParent(current))
        {
            if (current is Popup popup)
            {
                return popup;
            }
        }

        throw new InvalidOperationException("The color palette is not hosted in a popup.");
    }

    private static Window? Owner(FrameworkElement palette)
    {
        return PopupOf(palette).PlacementTarget is DependencyObject target
            ? Window.GetWindow(target)
            : null;
    }
}
