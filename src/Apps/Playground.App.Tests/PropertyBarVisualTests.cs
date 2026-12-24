using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Common.Core;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class PropertyBarVisualTests
{
    [Fact]
    public void Property_bars_match_the_locked_visual_rules_under_every_tool_switch()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));

                    AssertToolBar(window, "RectangleButton", "RectCloudPropertyBar", ["Border", "Fill"]);
                    Assert.Equal(
                        Visibility.Collapsed,
                        Assert.IsType<StackPanel>(Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).FindName("ScallopGroup")).Visibility);

                    AssertToolBar(window, "LineButton", "ShapePropertyBar", []);
                    Assert.Equal(
                        Visibility.Collapsed,
                        Assert.IsType<StackPanel>(Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar")).FindName("ArrowSizeGroup")).Visibility);

                    AssertToolBar(window, "ArrowButton", "ShapePropertyBar", ["Arrow Size"]);
                    Assert.Equal(
                        Visibility.Visible,
                        Assert.IsType<StackPanel>(Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar")).FindName("ArrowSizeGroup")).Visibility);

                    AssertToolBar(window, "CloudButton", "RectCloudPropertyBar", ["Border", "Fill", "Scallop"]);
                    Assert.Equal(
                        Visibility.Visible,
                        Assert.IsType<StackPanel>(Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).FindName("ScallopGroup")).Visibility);

                    AssertToolBar(window, "TextButton", "TextBoxPropertyBar", ["Border", "Fill"]);
                    AssertToolBar(window, "TypewriterButton", "TypewriterPropertyBar", []);
                    AssertToolBar(window, "CalloutButton", "CalloutPropertyBar", ["Border", "Fill"]);
                    AssertToolBar(window, "HighlightButton", "HighlightPropertyBar", []);
                    AssertToolBar(window, "StrikeThroughButton", "StrikePropertyBar", []);

                    Assert.IsType<Button>(window.FindName("NavSelectButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => AllBarsCollapsed(window));
                    AssertAllBarsCollapsed(window);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);

                    Assert.IsType<Button>(window.FindName("PanButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => AllBarsCollapsed(window));
                    AssertAllBarsCollapsed(window);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);

                    HostStampLibrary.Open(path).Add("Mark", StampPng());
                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => AllBarsCollapsed(window));
                    AssertAllBarsCollapsed(window);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);

                    RaiseEscape(window);
                    ViewerTestHost.Until(() => AllBarsCollapsed(window));
                    AssertAllBarsCollapsed(window);

                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    private static void AssertToolBar(SurfaceHostWindow window, string buttonName, string barName, string[] labels)
    {
        Assert.IsType<Button>(window.FindName(buttonName)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var bar = Assert.IsAssignableFrom<UserControl>(window.FindName(barName));
        ViewerTestHost.Until(() => bar.Visibility == Visibility.Visible);
        window.UpdateLayout();
        AssertOnlyVisible(window, barName);
        AssertLockedVisuals(bar, labels);
    }

    private static void AssertOnlyVisible(SurfaceHostWindow window, string barName)
    {
        foreach (var name in BarNames)
        {
            var bar = Assert.IsAssignableFrom<UserControl>(window.FindName(name));
            Assert.Equal(name == barName ? Visibility.Visible : Visibility.Collapsed, bar.Visibility);
        }
    }

    private static bool AllBarsCollapsed(SurfaceHostWindow window)
    {
        foreach (var name in BarNames)
        {
            if (window.FindName(name) is not UserControl bar || bar.Visibility != Visibility.Collapsed)
            {
                return false;
            }
        }

        return true;
    }

    private static void AssertAllBarsCollapsed(SurfaceHostWindow window)
    {
        foreach (var name in BarNames)
        {
            Assert.Equal(Visibility.Collapsed, Assert.IsAssignableFrom<UserControl>(window.FindName(name)).Visibility);
        }
    }

    private static readonly string[] BarNames =
    [
        "TextBoxPropertyBar",
        "TypewriterPropertyBar",
        "ShapePropertyBar",
        "RectCloudPropertyBar",
        "CalloutPropertyBar",
        "HighlightPropertyBar",
        "StrikePropertyBar"
    ];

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

    private static void ChooseStamp(SurfaceHostWindow window, string name)
    {
        var button = Assert.IsType<Button>(window.FindName("StampButton"));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var menu = Assert.IsType<ContextMenu>(button.ContextMenu);
        MenuItem? chosen = null;
        foreach (var item in menu.Items)
        {
            if (item is MenuItem menuItem && Equals(menuItem.Header, name))
            {
                chosen = menuItem;
                break;
            }
        }

        Assert.NotNull(chosen);
        chosen.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, active) || fault.Text.Length > 0, 10000);
    }

    private static void RaiseEscape(Window window)
    {
        var source = PresentationSource.FromVisual(window);
        Assert.NotNull(source);
        window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        });
    }

    private static byte[] StampPng()
    {
        const int size = 48;
        var pixels = new byte[size * size * 4];
        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
