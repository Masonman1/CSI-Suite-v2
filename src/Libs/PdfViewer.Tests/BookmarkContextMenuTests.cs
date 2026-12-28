using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkContextMenuTests
{
    [Fact]
    public void Go_to_bookmark_is_visible_and_disabled_when_the_item_has_no_page()
    {
        ViewerTestHost.RunSta(() =>
        {
            var invoked = false;
            var item = new TreeViewItem { Header = "Section", Tag = null };
            var window = new Window { Width = 240, Height = 180, Content = item };
            window.Show();
            try
            {
                item.ContextMenu = NavigationContextMenu.Create(SurfaceHostWindow.GoToBookmarkHeader, () => item.Tag is int, () => invoked = true);
                var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
                menu.IsOpen = true;
                var command = Assert.Single(menu.Items.OfType<MenuItem>());
                Assert.Equal(SurfaceHostWindow.GoToBookmarkHeader, command.Header);
                Assert.False(command.IsEnabled);
                command.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.False(invoked);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }

    [Fact]
    public void Go_to_bookmark_invokes_the_existing_navigation_when_the_item_has_a_page()
    {
        ViewerTestHost.RunSta(() =>
        {
            var invoked = 0;
            var item = new TreeViewItem { Header = "Chapter", Tag = 2 };
            var window = new Window { Width = 240, Height = 180, Content = item };
            window.Show();
            try
            {
                item.ContextMenu = NavigationContextMenu.Create(SurfaceHostWindow.GoToBookmarkHeader, () => item.Tag is int page && page >= 1, () => invoked++);
                var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
                menu.IsOpen = true;
                var command = Assert.Single(menu.Items.OfType<MenuItem>());
                Assert.Equal(SurfaceHostWindow.GoToBookmarkHeader, command.Header);
                Assert.True(command.IsEnabled);
                command.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.Equal(1, invoked);
            }
            finally
            {
                window.Content = null;
                window.Close();
            }
        });
    }
}
