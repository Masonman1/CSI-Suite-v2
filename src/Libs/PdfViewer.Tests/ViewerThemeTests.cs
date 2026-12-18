using System.Windows;
using System.Windows.Media;
using Common.UI;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ViewerThemeTests
{
    [Fact]
    public void Controls_resolve_theme_keys_without_a_host_dictionary()
    {
        ViewerTestHost.RunSta(() =>
        {
            var merged = Application.Current.Resources.MergedDictionaries;
            var saved = new ResourceDictionary[merged.Count];
            merged.CopyTo(saved, 0);
            merged.Clear();
            try
            {
                using var control = new PdfViewerControl();
                var bar = new MarkupPropertyBar();
                var theme = new ResourceDictionary();
                ThemeManager.Apply(theme);

                AssertOwnsTheme(control.Resources);
                AssertOwnsTheme(bar.Resources);
                Assert.Equal(theme["App.CloseButtonSize"], control.PrimaryClose.Width);
                Assert.Equal(theme["App.CloseButtonMargin"], control.PrimaryClose.Margin);
                Assert.Equal(theme["App.SwatchSize"], bar.SwatchButton.Width);
                Assert.Equal(theme["App.SwatchBorder"], bar.SwatchButton.BorderThickness);
                Assert.Equal(theme["App.BarPadding"], bar.Body.Padding);
                Assert.Equal(((SolidColorBrush)theme["App.Background"]).Color, BrushColor(bar.Background));
                Assert.Equal(((SolidColorBrush)theme["App.Foreground"]).Color, BrushColor(bar.Foreground));
                Assert.Equal(((SolidColorBrush)theme["App.Foreground"]).Color, BrushColor(control.PrimaryClose.Foreground));
            }
            finally
            {
                foreach (var dictionary in saved)
                {
                    merged.Add(dictionary);
                }
            }
        });
    }

    private static void AssertOwnsTheme(ResourceDictionary resources)
    {
        Assert.True(resources.Contains("App.Background"));
        Assert.True(resources.Contains("App.Foreground"));
        Assert.True(resources.Contains("App.CloseButtonSize"));
        Assert.True(resources.Contains("App.CloseButtonMargin"));
        Assert.True(resources.Contains("App.PaneTabBorder"));
        Assert.True(resources.Contains("App.SeparatorWidth"));
        Assert.True(resources.Contains("App.BarPadding"));
        Assert.True(resources.Contains("App.ItemMargin"));
        Assert.True(resources.Contains("App.SwatchSize"));
        Assert.True(resources.Contains("App.SwatchBorder"));
        Assert.True(resources.Contains("App.NumberWidth"));
        Assert.True(resources.Contains("App.SliderWidth"));
    }

    private static Color BrushColor(object brush)
    {
        return Assert.IsType<SolidColorBrush>(brush).Color;
    }
}
