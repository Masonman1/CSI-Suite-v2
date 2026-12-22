using System.Windows;

namespace Common.UI;

public static class ThemeManager
{
    private const string ThemePackUri = "/Common.UI;component/Themes/Theme.xaml";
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
