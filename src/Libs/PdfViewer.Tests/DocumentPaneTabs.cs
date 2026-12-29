using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

internal static class DocumentPaneTabs
{
    internal static DocumentPane LaidOutPane()
    {
        var page = new SurfacePageView();
        var root = new Grid();
        root.Children.Add(page);
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        page.Measure(new Size(400, 500));
        page.Arrange(new Rect(0, 0, 400, 500));
        var store = new UIPersistence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
        var pane = new DocumentPane(root, page, new DocumentViewPersistence(store, DocumentViewPersistence.Primary));
        root.Measure(new Size(400, 500));
        root.Arrange(new Rect(0, 0, 400, 500));
        return pane;
    }

    internal static void CloseTab(DocumentPane pane, DocumentSession session)
    {
        pane.Root.UpdateLayout();
        var strip = TabStrip(pane.Root);
        strip.UpdateLayout();
        for (var index = 0; index < pane.TabCount(); index++)
        {
            if (!ReferenceEquals(pane.SessionAt(index), session))
            {
                continue;
            }

            var item = Assert.IsType<TabItem>(strip.Items[index]);
            item.ApplyTemplate();
            item.UpdateLayout();
            Assert.IsType<Button>(FindCloseButton(item)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return;
        }

        throw new InvalidOperationException("The pane has no tab for that session.");
    }

    internal static SurfaceHostWindow OpenHost(string storePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storePath);
        var window = new SurfaceHostWindow(
            new UIPersistence(storePath),
            new WindowPlacement(),
            new StampLibrary(Path.Combine(Path.GetDirectoryName(storePath)!, "stamps")));
        window.Show();
        return window;
    }

    internal static NavigationList AttachNavigation(SurfaceHostWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var navigation = new NavigationList();
        navigation.Attach(
            Assert.IsType<Grid>(window.FindName("PageHost")),
            Assert.IsType<Grid>(window.FindName("BookmarkHost")),
            bookmark => new TreeViewItem { Header = bookmark.Title });
        return navigation;
    }

    internal static TabControl HostStrip(SurfaceHostWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
        return TabStrip(pane);
    }

    internal static void SelectTab(TabControl strip, int index)
    {
        ArgumentNullException.ThrowIfNull(strip);
        Assert.IsType<TabItem>(strip.Items[index]).IsSelected = true;
    }

    internal static void CloseTab(TabControl strip, int index)
    {
        ArgumentNullException.ThrowIfNull(strip);
        strip.UpdateLayout();
        var item = Assert.IsType<TabItem>(strip.Items[index]);
        item.ApplyTemplate();
        item.UpdateLayout();
        Assert.IsType<Button>(FindCloseButton(item)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static TabControl TabStrip(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is TabControl tabs)
            {
                return tabs;
            }
        }

        throw new InvalidOperationException("The pane has no tab strip.");
    }

    private static Button? FindCloseButton(DependencyObject root)
    {
        if (root is Button button)
        {
            return button;
        }

        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var childIndex = 0; childIndex < children; childIndex++)
        {
            if (FindCloseButton(VisualTreeHelper.GetChild(root, childIndex)) is Button found)
            {
                return found;
            }
        }

        return null;
    }
}
