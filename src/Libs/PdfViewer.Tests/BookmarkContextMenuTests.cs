using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkContextMenuTests
{
    [Fact]
    public void Right_click_set_to_current_page_updates_a_flat_bookmark_without_changing_selection_or_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            AssertSelected(window, "Alpha");
            FocusPage(window);
            Assert.Equal(3, FindBookmark(Memory(window), "Gamma").Page);
            var before = Hash(path);
            RightClick(window, "Gamma");
            AssertSelected(window, "Alpha");
            Assert.Equal("4", PageText(window));
            AssertPageFocused(window);
            SetToCurrentPage(window, "Gamma");
            AssertSelected(window, "Alpha");
            Assert.Equal("4", PageText(window));
            Assert.Equal(4, FindBookmark(Memory(window), "Gamma").Page);
            Assert.Equal(1, FindBookmark(Memory(window), "Alpha").Page);
            Assert.Equal(4, Find(window.CurrentBookmarkTree, "Gamma").Tag);
            Assert.True(Session(window).IsDirty);
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.Equal(3, FindBookmark(Disk(path), "Gamma").Page);
            AssertPageFocused(window);
            AssertNoGoToBookmark(window.CurrentBookmarkTree);

            Save(window);
            Assert.Equal(4, FindBookmark(Disk(path), "Gamma").Page);
            Assert.Equal(1, FindBookmark(Disk(path), "Alpha").Page);
        });
    }

    [Fact]
    public void Right_click_set_to_current_page_updates_a_nested_bookmark_without_changing_selection_or_page()
    {
        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Assert.Equal("8", PageText(window));
            AssertSelected(window, "E2.01");
            Click(window, "NextPageButton");
            Assert.Equal("9", PageText(window));
            AssertSelected(window, "E2.01");
            FocusPage(window);
            var before = Hash(path);
            RightClick(window, "E3.01");
            AssertSelected(window, "E2.01");
            Assert.False(Find(window.CurrentBookmarkTree, "E3.01").IsSelected);
            Assert.Equal("9", PageText(window));
            AssertPageFocused(window);
            SetToCurrentPage(window, "E3.01");
            AssertSelected(window, "E2.01");
            Assert.False(Find(window.CurrentBookmarkTree, "E3.01").IsSelected);
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            Assert.Equal("9", PageText(window));
            Assert.Equal(9, Memory(window)[2].Children[1].Page);
            Assert.Equal(8, Memory(window)[2].Children[0].Page);
            Assert.Equal(9, Find(window.CurrentBookmarkTree, "E3.01").Tag);
            AssertHighlighted(window, "E2.01");
            Assert.True(Session(window).IsDirty);
            Assert.Equal(before, Hash(path));
            Assert.Equal(14, Disk(path)[2].Children[1].Page);
            AssertPageFocused(window);
            AssertNoGoToBookmark(window.CurrentBookmarkTree);

            Save(window);
            Assert.Equal(9, Disk(path)[2].Children[1].Page);
            Assert.Equal(8, Disk(path)[2].Children[0].Page);
        });
    }

    [Fact]
    public void Right_click_set_to_current_page_leaves_an_empty_selection_empty()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            ClearSelection(window);
            Assert.Null(window.CurrentBookmarkTree.SelectedItem);
            FocusPage(window);
            var before = Hash(path);
            RightClick(window, "Beta");
            Assert.Null(window.CurrentBookmarkTree.SelectedItem);
            AssertPageFocused(window);
            SetToCurrentPage(window, "Beta");
            Assert.Null(window.CurrentBookmarkTree.SelectedItem);
            Assert.Equal("4", PageText(window));
            Assert.Equal(4, FindBookmark(Memory(window), "Beta").Page);
            Assert.True(Session(window).IsDirty);
            Assert.Equal(before, Hash(path));
            AssertPageFocused(window);
        });
    }

    [Fact]
    public void Set_to_current_page_is_disabled_when_there_is_no_valid_current_page()
    {
        ViewerTestHost.Run(() =>
        {
            var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-menu-" + Guid.NewGuid().ToString("N"), "ui.json");
            var window = DocumentPaneTabs.OpenHost(storePath);
            try
            {
                ShowBookmarks(window);
                Assert.Empty(window.CurrentBookmarkTree.Items);
                var orphan = new TreeViewItem { Header = "Orphan" };
                orphan.ContextMenu = NavigationContextMenu.Create(
                    new NavigationMenuCommand(
                        "Set to Current Page",
                        () => false,
                        () => throw new InvalidOperationException("The disabled item must not run.")));
                window.CurrentBookmarkTree.Items.Add(orphan);
                window.UpdateLayout();
                var menu = Assert.IsType<ContextMenu>(orphan.ContextMenu);
                menu.PlacementTarget = orphan;
                menu.IsOpen = true;
                var item = Assert.Single(menu.Items.OfType<MenuItem>());
                Assert.Equal("Set to Current Page", item.Header);
                Assert.False(item.IsEnabled);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                menu.IsOpen = false;
            }
            finally
            {
                window.Close();
                ViewerTestHost.Await(window.PlacementSaved);
                var directory = Path.GetDirectoryName(storePath);
                if (directory is not null && Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        });
    }

    [Fact]
    public void Toolbar_set_destination_still_points_the_selected_bookmark_at_the_current_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            AssertSelected(window, "Alpha");
            var before = Hash(path);
            Click(window, "BookmarkSetDestinationButton");
            AssertSelected(window, "Alpha");
            Assert.Equal(4, FindBookmark(Memory(window), "Alpha").Page);
            Assert.Equal(2, FindBookmark(Memory(window), "Beta").Page);
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(4, FindBookmark(Disk(path), "Alpha").Page);
        });
    }

    [Fact]
    public void Nested_first_click_still_selects_the_child_after_set_to_current_page()
    {
        WithHost(WriteNested, (window, _) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Click(window, "NextPageButton");
            RightClick(window, "E4.01");
            SetToCurrentPage(window, "E4.01");
            AssertSelected(window, "E2.01");
            ClickBookmark(window, "E3.01");
            Assert.Equal("14", PageText(window));
            AssertSelected(window, "E3.01");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            AssertHighlighted(window, "E3.01");
        });
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-menu-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            write(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.PageCount > 0, 10000);
                    window.UpdateLayout();
                    body(window, path);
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
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static void ShowBookmarks(SurfaceHostWindow window)
    {
        var tabs = Assert.IsType<TabControl>(Assert.IsType<Border>(window.FindName("SidePane")).Child);
        Assert.IsType<TabItem>(tabs.Items[1]).IsSelected = true;
        window.UpdateLayout();
    }

    private static void Select(SurfaceHostWindow window, string title)
    {
        Find(window.CurrentBookmarkTree, title).IsSelected = true;
        window.UpdateLayout();
    }

    private static void ClearSelection(SurfaceHostWindow window)
    {
        if (window.CurrentBookmarkTree.SelectedItem is TreeViewItem selected)
        {
            selected.IsSelected = false;
        }

        window.UpdateLayout();
    }

    private static void ClickBookmark(SurfaceHostWindow window, string title)
    {
        var tree = window.CurrentBookmarkTree;
        var item = Find(tree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        Keyboard.Focus(item);
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        });
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent
        });
        tree.UpdateLayout();
    }

    private static void RightClick(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right)
        {
            RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent
        });
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right)
        {
            RoutedEvent = UIElement.MouseRightButtonDownEvent
        });
        window.UpdateLayout();
    }

    private static void SetToCurrentPage(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
        menu.PlacementTarget = item;
        menu.IsOpen = true;
        window.UpdateLayout();
        var items = menu.Items.OfType<MenuItem>().ToArray();
        Assert.Equal(2, items.Length);
        var menuItem = items[0];
        Assert.Equal("Set to Current Page", menuItem.Header);
        Assert.Equal("Move page…", items[1].Header);
        Assert.True(menuItem.IsEnabled);
        Assert.DoesNotContain(menu.Items.OfType<MenuItem>(), entry => Equals(entry.Header, "Go to bookmark"));
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.IsOpen = false;
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
    }

    private static void FocusPage(SurfaceHostWindow window)
    {
        var page = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
        Assert.True(page.Focus());
        window.UpdateLayout();
        AssertPageFocused(window);
    }

    private static void AssertPageFocused(SurfaceHostWindow window)
    {
        var page = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
        Assert.True(page.IsKeyboardFocusWithin || page.IsKeyboardFocused);
        Assert.False(window.CurrentBookmarkTree.IsKeyboardFocusWithin);
        Assert.IsType<SurfacePageView>(Keyboard.FocusedElement);
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
    }

    private static void Save(SurfaceHostWindow window)
    {
        var session = Session(window);
        Assert.True(session.IsDirty);
        Assert.IsType<MenuItem>(window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        window.UpdateLayout();
        ViewerTestHost.Until(() => !session.IsDirty);
        Assert.False(session.IsDirty);
    }

    private static DocumentSession Session(SurfaceHostWindow window)
    {
        return Assert.IsType<DocumentSession>(window.Session);
    }

    private static IReadOnlyList<PdfBookmark> Memory(SurfaceHostWindow window)
    {
        return Session(window).Bookmarks;
    }

    private static IReadOnlyList<PdfBookmark> Disk(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return PdfPageImport.Bookmarks(memory.ToArray());
    }

    private static string[] DiskTitles(string path)
    {
        var bookmarks = Disk(path);
        var titles = new string[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            titles[index] = bookmarks[index].Title;
        }

        return titles;
    }

    private static string Hash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void AssertSelected(SurfaceHostWindow window, string title)
    {
        var tree = window.CurrentBookmarkTree;
        var item = Find(tree, title);
        Assert.True(item.IsSelected);
        Assert.Same(item, tree.SelectedItem);
    }

    private static void AssertHighlighted(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        var header = HeaderBorder(item);
        Assert.NotNull(header);
        var brush = Assert.IsType<SolidColorBrush>(header.Background);
        Assert.Equal(SystemColors.HighlightColor, brush.Color);
    }

    private static void AssertNoGoToBookmark(ItemsControl parent)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
            Assert.DoesNotContain(menu.Items.OfType<MenuItem>(), menuItem => Equals(menuItem.Header, "Go to bookmark"));
            AssertNoGoToBookmark(item);
        }
    }

    private static PdfBookmark FindBookmark(IReadOnlyList<PdfBookmark> bookmarks, string title)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Title == title)
            {
                return bookmark;
            }

            foreach (var child in bookmark.Children)
            {
                if (child.Title == title)
                {
                    return child;
                }

                foreach (var nested in child.Children)
                {
                    if (nested.Title == title)
                    {
                        return nested;
                    }
                }
            }
        }

        throw new InvalidOperationException("Bookmark '" + title + "' is not in the tree.");
    }

    private static TreeViewItem Find(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (Header(item) == title)
            {
                return item;
            }

            if (item.Items.Count > 0 && TryFind(item, title) is TreeViewItem nested)
            {
                return nested;
            }
        }

        throw new InvalidOperationException("Bookmark '" + title + "' is not in the tree.");
    }

    private static TreeViewItem? TryFind(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (Header(item) == title)
            {
                return item;
            }

            if (TryFind(item, title) is TreeViewItem nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static string Header(object entry)
    {
        return Assert.IsType<TreeViewItem>(entry).Header?.ToString() ?? string.Empty;
    }

    private static Border? HeaderBorder(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Border border && border.Name == "Bd")
            {
                return border;
            }

            if (HeaderBorder(child) is Border nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static string PageText(SurfaceHostWindow window)
    {
        return Assert.IsType<TextBox>(window.FindName("PageField")).Text;
    }

    private static void WriteFlat(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(item => item.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Two", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Three", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Four", 72, 520, "Helvetica", 12))
            .AddBookmark("Alpha", 0)
            .AddBookmark("Beta", 1)
            .AddBookmark("Gamma", 2)
            .Save(path);
    }

    private static void WriteNested(string path)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 1; page <= 20; page++)
        {
            var number = page;
            builder.AddPage(new PdfSize(1224, 792), item => item.AddText("Page " + number, 72, 520, "Helvetica", 12));
        }

        builder.AddBookmark("Cover", bookmark => bookmark.ToPage(0).FitPage());
        builder.AddBookmark("Index", bookmark => bookmark.ToPage(3).FitPage());
        builder.AddBookmark("Sheets", bookmark => bookmark
            .ToPage(7)
            .AddChild("E2.01", child => child.ToPage(7).FitPage())
            .AddChild("E3.01", child => child.ToPage(13).FitPage())
            .AddChild("E4.01", child => child.ToPage(17).FitPage()));
        builder.Save(path);
    }
}
