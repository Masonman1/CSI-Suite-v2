using System.Windows;
using System.Diagnostics.CodeAnalysis;

namespace Common.UI;

public static class ThemeManager
{
    [SuppressMessage("NDepend", "ND2209:UriFieldsShouldBeOfTypeSystemUri", Justification = "Pack URI strings are WPF resource paths, not System.Uri values.")]
    private const string ThemePackUri = "/Common.UI;component/Themes/Theme.xaml";
    [SuppressMessage("NDepend", "ND2209:UriFieldsShouldBeOfTypeSystemUri", Justification = "Pack URI strings are WPF resource paths, not System.Uri values.")]
    private const string PropertyBarPackUri = "/Common.UI;component/Themes/PropertyBar.xaml";

    public static void Apply(ResourceDictionary target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var theme = new ResourceDictionary
        {
            Source = new Uri(ThemePackUri, UriKind.Relative)
        };
        target.MergedDictionaries.Add(theme);

        var propertyBar = new ResourceDictionary
        {
            Source = new Uri(PropertyBarPackUri, UriKind.Relative)
        };
        target.MergedDictionaries.Add(propertyBar);
    }
}
