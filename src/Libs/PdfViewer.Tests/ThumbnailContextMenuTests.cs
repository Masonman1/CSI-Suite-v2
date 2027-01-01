using System.IO;
using System.Windows;
using System.Windows.Controls;
using Common.Core;
using Common.UI;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailContextMenuTests
{
    [Fact]
    public void Go_to_page_is_visible_and_disabled_when_it_does_not_apply()
    {
        ViewerTestHost.RunSta(() =>
        {
            var window = ShownWindow();
            try
            {
                var invoked = false;
                var menu = NavigationContextMenu.Create(
                    new NavigationMenuCommand(PagesPanel.GoToPageHeader, () => false, () => invoked = true));
                window.ContextMenu = menu;
                menu.IsOpen = true;
                var item = Assert.Single(menu.Items.OfType<MenuItem>());
                Assert.Equal(PagesPanel.GoToPageHeader, item.Header);
                Assert.False(item.IsEnabled);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.False(invoked);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Go_to_page_invokes_the_supplied_navigation_when_enabled()
    {
        ViewerTestHost.RunSta(() =>
        {
            var window = ShownWindow();
            try
            {
                var invoked = 0;
                var menu = NavigationContextMenu.Create(
                    new NavigationMenuCommand(PagesPanel.GoToPageHeader, () => true, () => invoked++));
                window.ContextMenu = menu;
                menu.IsOpen = true;
                var item = Assert.Single(menu.Items.OfType<MenuItem>());
                Assert.Equal(PagesPanel.GoToPageHeader, item.Header);
                Assert.True(item.IsEnabled);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.Equal(1, invoked);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Pages_panel_right_click_opens_go_to_page_and_reports_the_thumbnail_identity()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.RunSta(() =>
            {
                using var session = new DocumentSession();
                ViewerTestHost.Open(session, path);
                var window = ShownWindow();
                var list = new ListBox
                {
                    ItemsPanel = WrapPanelTemplate()
                };
                window.Content = list;
                var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-menu-" + Guid.NewGuid().ToString("N"), "ui.json");
                var host = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ThemeManager.Apply(window.Resources);
                    var thumbs = DocumentPaneTabs.AttachNavigation(host);
                    thumbs.Reset(session);
                    list.ItemsSource = thumbs.Ordered(session);
                    window.UpdateLayout();
                    var chosen = 0;
                    var panel = new PagesPanel(list, () => list, window, () => session, _ => { });
                    panel.GoToPage += identity => chosen = identity;
                    var first = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                    var center = first.TranslatePoint(new Point(first.ActualWidth / 2, first.ActualHeight / 2), list);
                    panel.RightDown(center);
                    var menu = Assert.IsType<ContextMenu>(list.ContextMenu);
                    var items = menu.Items.OfType<MenuItem>().ToArray();
                    Assert.Equal(3, items.Length);
                    var item = items[0];
                    Assert.Equal(PagesPanel.GoToPageHeader, item.Header);
                    Assert.True(item.IsEnabled);
                    Assert.Equal(PagesPanel.ExtractPagesHeader, items[1].Header);
                    Assert.True(items[1].IsEnabled);
                    Assert.Equal(PagesPanel.SplitDocumentHeader, items[2].Header);
                    Assert.True(items[2].IsEnabled);
                    item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Equal(session.IdentityAt(0), chosen);
                }
                finally
                {
                    window.Content = null;
                    window.Close();
                    host.Close();
                    ViewerTestHost.Await(host.PlacementSaved);
                    var directory = Path.GetDirectoryName(storePath);
                    if (directory is not null && Directory.Exists(directory))
                    {
                        Directory.Delete(directory, true);
                    }
                }
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Pages_panel_right_click_disables_go_to_page_when_no_document_is_open()
    {
        ViewerTestHost.RunSta(() =>
        {
            var window = ShownWindow();
            var list = new ListBox();
            window.Content = list;
            try
            {
                ThemeManager.Apply(window.Resources);
                window.UpdateLayout();
                var chosen = 0;
                var panel = new PagesPanel(list, () => list, window, () => null, _ => { });
                panel.GoToPage += identity => chosen = identity;
                panel.RightDown(new Point(8, 8));
                var menu = Assert.IsType<ContextMenu>(list.ContextMenu);
                var items = menu.Items.OfType<MenuItem>().ToArray();
                Assert.Equal(3, items.Length);
                var item = items[0];
                Assert.Equal(PagesPanel.GoToPageHeader, item.Header);
                Assert.False(item.IsEnabled);
                Assert.Equal(PagesPanel.ExtractPagesHeader, items[1].Header);
                Assert.False(items[1].IsEnabled);
                Assert.Equal(PagesPanel.SplitDocumentHeader, items[2].Header);
                Assert.False(items[2].IsEnabled);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.Equal(0, chosen);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    private static Window ShownWindow()
    {
        var window = new Window
        {
            Width = 240,
            Height = 320
        };
        window.Show();
        return window;
    }

    private static ItemsPanelTemplate WrapPanelTemplate()
    {
        var factory = new FrameworkElementFactory(typeof(WrapPanel));
        var template = new ItemsPanelTemplate(factory);
        template.Seal();
        return template;
    }
}
