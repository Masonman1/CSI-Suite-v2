using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.UI;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PropertyBarHostTests
{
    [Fact]
    public void Property_bars_keep_the_locked_visual_rules_in_a_plain_window()
    {
        ViewerTestHost.Run(() =>
        {
            AssertHosted(new TextBoxPropertyBar(), ["Border", "Fill"]);
            AssertHosted(new TypewriterPropertyBar(), []);
            var shape = new ShapePropertyBar();
            AssertHosted(shape, []);
            shape.Show(Colors.Red, 3, showArrowSize: true, 10);
            AssertHosted(shape, ["Arrow Size"]);
            var rectCloud = new RectCloudPropertyBar();
            AssertHosted(rectCloud, ["Border", "Fill"]);
            rectCloud.ShowScallop(true, 12);
            AssertHosted(rectCloud, ["Border", "Fill", "Scallop"]);
            AssertHosted(new CalloutPropertyBar(), ["Border", "Fill"]);
            AssertHosted(new HighlightPropertyBar(), []);
            AssertHosted(new StrikePropertyBar(), []);
        });
    }

    [Fact]
    public void Property_bar_types_do_not_depend_on_SurfaceHostWindow_or_DocumentPane()
    {
        Type[] bars =
        [
            typeof(TextBoxPropertyBar),
            typeof(TypewriterPropertyBar),
            typeof(ShapePropertyBar),
            typeof(RectCloudPropertyBar),
            typeof(CalloutPropertyBar),
            typeof(HighlightPropertyBar),
            typeof(StrikePropertyBar)
        ];

        foreach (var bar in bars)
        {
            AssertNoHostType(bar);
        }
    }

    private static void AssertHosted(UserControl bar, string[] labels)
    {
        var window = new Window
        {
            Width = 900,
            Height = 120,
            Content = bar
        };
        ThemeManager.Apply(window.Resources);
        try
        {
            window.Show();
            window.UpdateLayout();
            Assert.IsNotType<SurfaceHostWindow>(window);
            Assert.Null(FindAncestor<SurfaceHostWindow>(bar));
            AssertLockedVisuals(bar, labels);
        }
        finally
        {
            window.Content = null;
            window.Close();
        }
    }

    private static void AssertNoHostType(Type bar)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var field in bar.GetFields(flags))
        {
            Assert.False(IsHostType(field.FieldType), bar.Name + " field " + field.Name);
        }

        foreach (var property in bar.GetProperties(flags))
        {
            Assert.False(IsHostType(property.PropertyType), bar.Name + " property " + property.Name);
        }

        foreach (var constructor in bar.GetConstructors(flags))
        {
            foreach (var parameter in constructor.GetParameters())
            {
                Assert.False(IsHostType(parameter.ParameterType), bar.Name + " constructor");
            }
        }

        foreach (var method in bar.GetMethods(flags))
        {
            Assert.False(IsHostType(method.ReturnType), bar.Name + " method " + method.Name);
            foreach (var parameter in method.GetParameters())
            {
                Assert.False(IsHostType(parameter.ParameterType), bar.Name + " method " + method.Name);
            }
        }
    }

    private static bool IsHostType(Type type)
    {
        return type == typeof(SurfaceHostWindow) || type == typeof(DocumentPane);
    }

    private static T? FindAncestor<T>(DependencyObject node)
        where T : DependencyObject
    {
        for (var current = VisualTreeHelper.GetParent(node); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }

    private static void AssertLockedVisuals(UserControl bar, string[] labels)
    {
        var height = Assert.IsType<double>(bar.FindResource("App.PropertyControlHeight"));
        Assert.Equal(22d, height);
        AssertControlHeights(bar, height);
        AssertSharpIcons(bar);
        AssertSeparators(bar);
        AssertLabels(bar, labels);
    }

    private static void AssertControlHeights(DependencyObject root, double height)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is FrameworkElement element && element.Visibility != Visibility.Visible)
            {
                continue;
            }

            if (child is ComboBox combo)
            {
                Assert.Equal(height, combo.ActualHeight);
                continue;
            }

            if (child is Button or TextBox)
            {
                Assert.Equal(height, Assert.IsAssignableFrom<FrameworkElement>(child).ActualHeight);
            }

            AssertControlHeights(child, height);
        }
    }

    private static void AssertSharpIcons(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Image image && image.Visibility == Visibility.Visible)
            {
                var size = Assert.IsType<double>(image.FindResource("App.PropertyIconHeight"));
                Assert.Equal(22d, size);
                Assert.Equal(size, image.Width);
                Assert.Equal(size, image.Height);
                Assert.Equal(size, image.ActualWidth);
                Assert.Equal(size, image.ActualHeight);
                Assert.Equal(Stretch.None, image.Stretch);
                Assert.True(image.SnapsToDevicePixels);
                Assert.Equal(BitmapScalingMode.NearestNeighbor, RenderOptions.GetBitmapScalingMode(image));
                var pixels = Assert.IsAssignableFrom<BitmapSource>(image.Source);
                Assert.Equal(22, pixels.PixelWidth);
                Assert.Equal(22, pixels.PixelHeight);
            }

            AssertSharpIcons(child);
        }
    }

    private static void AssertSeparators(UserControl bar)
    {
        var root = Assert.IsType<StackPanel>(bar.Content);
        var separatorMargin = Assert.IsType<Thickness>(bar.FindResource("App.PropertySeparatorMargin"));
        var separatorWidth = Assert.IsType<double>(bar.FindResource("App.SeparatorWidth"));
        Assert.Equal(new Thickness(6, 4, 6, 4), separatorMargin);
        var children = ShownChildren(root);
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is not Border separator || separator.Width != separatorWidth)
            {
                continue;
            }

            Assert.Equal(separatorMargin, separator.Margin);
            Assert.Equal(separatorWidth, separator.Width);
            Assert.True(separator.ActualWidth > 0);
            Assert.True(index > 0);
            Assert.True(index < children.Count - 1);
            var previous = LastShownControl(children[index - 1]);
            var next = FirstShownControl(children[index + 1]);
            Assert.NotNull(previous);
            Assert.NotNull(next);
            Assert.Equal(0, next.Margin.Left);
            AssertGap(previous, separator, bar, separatorMargin.Left);
            AssertGap(separator, next, bar, separatorMargin.Right);
        }
    }

    private static void AssertGap(FrameworkElement left, FrameworkElement right, UserControl bar, double expected)
    {
        var leftEnd = left.TranslatePoint(new Point(left.ActualWidth, 0), bar).X;
        var rightStart = right.TranslatePoint(new Point(0, 0), bar).X;
        Assert.InRange(Math.Abs(rightStart - leftEnd - expected), 0, 1);
    }

    private static List<FrameworkElement> ShownChildren(Panel root)
    {
        var shown = new List<FrameworkElement>();
        foreach (var child in root.Children)
        {
            if (child is FrameworkElement element && element.Visibility == Visibility.Visible)
            {
                shown.Add(element);
            }
        }

        return shown;
    }

    private static FrameworkElement? FirstShownControl(DependencyObject root)
    {
        if (root is FrameworkElement self && self.Visibility != Visibility.Visible)
        {
            return null;
        }

        if (root is Button or TextBox or ComboBox or TextBlock)
        {
            return (FrameworkElement)root;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FirstShownControl(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static FrameworkElement? LastShownControl(DependencyObject root)
    {
        if (root is FrameworkElement self && self.Visibility != Visibility.Visible)
        {
            return null;
        }

        if (root is Button or TextBox or ComboBox)
        {
            return (FrameworkElement)root;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = count - 1; index >= 0; index--)
        {
            var found = LastShownControl(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void AssertLabels(UserControl bar, string[] expected)
    {
        var found = new List<string>();
        CollectLabels(bar, found);
        Assert.Equal(expected, found);
    }

    private static void CollectLabels(DependencyObject root, List<string> found)
    {
        if (root is ComboBox)
        {
            return;
        }

        if (root is FrameworkElement element && element.Visibility != Visibility.Visible)
        {
            return;
        }

        if (root is TextBlock block && block.Text != "%")
        {
            found.Add(block.Text);
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            CollectLabels(VisualTreeHelper.GetChild(root, index), found);
        }
    }
}
