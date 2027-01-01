using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkSelectionTests
{
    [Fact]
    public void Clicking_bookmarks_loads_each_page_and_selects_the_clicked_item()
    {
        WithHost(3, ["Alpha", "Beta", "Gamma"], [0, 1, 2], (window, _) =>
        {
            ShowBookmarks(window);
            var tree = window.CurrentBookmarkTree;
            Assert.Equal(3, tree.Items.Count);
            AssertSelected(tree, "Alpha");
            Assert.Equal("1", PageText(window));

            SelectBookmark(tree, "Beta");
            Assert.Equal("2", PageText(window));
            AssertSelected(tree, "Beta");
            AssertHighlighted(tree, "Beta");

            SelectBookmark(tree, "Gamma");
            Assert.Equal("3", PageText(window));
            AssertSelected(tree, "Gamma");
            AssertHighlighted(tree, "Gamma");

            SelectBookmark(tree, "Alpha");
            Assert.Equal("1", PageText(window));
            AssertSelected(tree, "Alpha");
            AssertHighlighted(tree, "Alpha");
        });
    }

    [Fact]
    public void Clicking_a_nested_bookmark_loads_the_page_and_selects_the_child_on_the_first_click()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = StorePath();
        try
        {
            WriteNested(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, path);
                    ShowBookmarks(window);
                    var tree = window.CurrentBookmarkTree;
                    ClickBookmark(tree, "Index");
                    Assert.Equal("4", PageText(window));
                    AssertSelected(tree, "Index");

                    ClickBookmark(tree, "E2.01");
                    Assert.Equal("8", PageText(window));
                    AssertSelected(tree, "E2.01");
                    Assert.False(Find(tree, "Sheets").IsSelected);
                    AssertHighlighted(tree, "E2.01");

                    ClickBookmark(tree, "E3.01");
                    Assert.Equal("14", PageText(window));
                    AssertSelected(tree, "E3.01");
                    Assert.False(Find(tree, "Sheets").IsSelected);
                    AssertHighlighted(tree, "E3.01");

                    Click(window, "NextPageButton");
                    Assert.Equal("15", PageText(window));
                    AssertSelected(tree, "E3.01");

                    Click(window, "PreviousPageButton");
                    Assert.Equal("14", PageText(window));
                    AssertSelected(tree, "E3.01");

                    window.CurrentPageList.SelectedIndex = 17;
                    Assert.Equal("18", PageText(window));
                    AssertSelected(tree, "E4.01");

                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    field.Text = "20";
                    field.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    Assert.Equal("20", PageText(window));
                    AssertSelected(tree, "E5.01");
                    AssertHighlighted(tree, "E5.01");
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
            Delete(path);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Other_page_changes_move_the_bookmark_highlight_to_the_matching_page()
    {
        WithHost(4, ["Alpha", "Beta", "Gamma"], [0, 1, 2], (window, _) =>
        {
            ShowBookmarks(window);
            var tree = window.CurrentBookmarkTree;
            AssertSelected(tree, "Alpha");

            Click(window, "NextPageButton");
            Assert.Equal("2", PageText(window));
            AssertSelected(tree, "Beta");
            AssertHighlighted(tree, "Beta");

            Click(window, "NextPageButton");
            Assert.Equal("3", PageText(window));
            AssertSelected(tree, "Gamma");

            Click(window, "PreviousPageButton");
            Assert.Equal("2", PageText(window));
            AssertSelected(tree, "Beta");

            window.CurrentPageList.SelectedIndex = 0;
            Assert.Equal("1", PageText(window));
            AssertSelected(tree, "Alpha");

            var field = Assert.IsType<TextBox>(window.FindName("PageField"));
            field.Text = "3";
            field.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.Equal("3", PageText(window));
            AssertSelected(tree, "Gamma");

            Click(window, "NextPageButton");
            Assert.Equal("4", PageText(window));
            AssertSelected(tree, "Gamma");
        });
    }

    [Fact]
    public void Tabs_keep_bookmark_click_and_highlight_with_the_document()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = StorePath();
        try
        {
            Write(firstPath, "One", 3, ["Alpha", "Beta", "Gamma"], [0, 1, 2]);
            Write(secondPath, "Two", 3, ["Red", "Green", "Blue"], [0, 1, 2]);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, firstPath);
                    ShowBookmarks(window);
                    SelectBookmark(window.CurrentBookmarkTree, "Gamma");
                    Assert.Equal("3", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Gamma");

                    Open(window, secondPath);
                    ShowBookmarks(window);
                    Assert.Equal("Red", Header(window.CurrentBookmarkTree.Items[0]));
                    SelectBookmark(window.CurrentBookmarkTree, "Green");
                    Assert.Equal("2", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Green");

                    var strip = DocumentPaneTabs.HostStrip(window);
                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Alpha");
                    ShowBookmarks(window);
                    Assert.Equal("3", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Gamma");
                    AssertHighlighted(window.CurrentBookmarkTree, "Gamma");

                    DocumentPaneTabs.SelectTab(strip, 1);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Red");
                    ShowBookmarks(window);
                    Assert.Equal("2", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Green");
                    AssertHighlighted(window.CurrentBookmarkTree, "Green");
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
            Delete(firstPath);
            Delete(secondPath);
            DeleteStore(storePath);
        }
    }

    [Fact]
    public void Split_panes_keep_bookmark_click_and_highlight_with_the_focused_document()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = StorePath();
        try
        {
            Write(firstPath, "One", 3, ["Alpha", "Beta", "Gamma"], [0, 1, 2]);
            Write(secondPath, "Two", 3, ["Red", "Green", "Blue"], [0, 1, 2]);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, firstPath);
                    Click(window, "SplitVerticalButton");
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    ViewerTestHost.Until(() => grid.Children.Count == 3);
                    window.UpdateLayout();

                    Open(window, secondPath);
                    ShowBookmarks(window);
                    Assert.Equal("Red", Header(window.CurrentBookmarkTree.Items[0]));
                    SelectBookmark(window.CurrentBookmarkTree, "Blue");
                    Assert.Equal("3", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Blue");
                    AssertHighlighted(window.CurrentBookmarkTree, "Blue");

                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Activate(primary);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Alpha");
                    ShowBookmarks(window);
                    Assert.Equal("1", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Alpha");

                    SelectBookmark(window.CurrentBookmarkTree, "Beta");
                    Assert.Equal("2", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Beta");
                    AssertHighlighted(window.CurrentBookmarkTree, "Beta");

                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Activate(second);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Red");
                    ShowBookmarks(window);
                    Assert.Equal("3", PageText(window));
                    AssertSelected(window.CurrentBookmarkTree, "Blue");
                    AssertHighlighted(window.CurrentBookmarkTree, "Blue");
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
            Delete(firstPath);
            Delete(secondPath);
            DeleteStore(storePath);
        }
    }

    private static void WithHost(int pages, string[] titles, int[] pageIndexes, Action<SurfaceHostWindow, DocumentSession> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = StorePath();
        try
        {
            Write(path, "Page", pages, titles, pageIndexes);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, path);
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    body(window, session);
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
            Delete(path);
            DeleteStore(storePath);
        }
    }

    private static void Open(SurfaceHostWindow window, string path)
    {
        ViewerTestHost.Await(window.OpenDocumentAsync(path));
        ViewerTestHost.Until(() => window.Session is DocumentSession session && session.PageCount > 0, 10000);
        window.UpdateLayout();
    }

    private static void ShowBookmarks(SurfaceHostWindow window)
    {
        var tabs = Assert.IsType<TabControl>(Assert.IsType<Border>(window.FindName("SidePane")).Child);
        Assert.IsType<TabItem>(tabs.Items[1]).IsSelected = true;
        window.UpdateLayout();
    }

    private static void SelectBookmark(TreeView tree, string title)
    {
        Find(tree, title).IsSelected = true;
    }

    private static void ClickBookmark(TreeView tree, string title)
    {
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

    private static void AssertSelected(TreeView tree, string title)
    {
        var item = Find(tree, title);
        Assert.True(item.IsSelected);
        Assert.Same(item, tree.SelectedItem);
        foreach (var other in Titles(tree))
        {
            if (other != title)
            {
                Assert.False(Find(tree, other).IsSelected);
            }
        }
    }

    private static void AssertHighlighted(TreeView tree, string title)
    {
        var item = Find(tree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        var header = HeaderBorder(item);
        Assert.NotNull(header);
        var brush = Assert.IsType<SolidColorBrush>(header.Background);
        Assert.Equal(SystemColors.HighlightColor, brush.Color);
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

    private static List<string> Titles(ItemsControl parent)
    {
        var titles = new List<string>();
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            titles.Add(Header(item));
            titles.AddRange(Titles(item));
        }

        return titles;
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

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
    }

    private static void Activate(SurfacePageView view)
    {
        view.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        });
    }

    private static void Write(string path, string text, int pages, string[] titles, int[] pageIndexes)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(item => item.AddText(text, 72, 520, "Helvetica", 12));
        }

        for (var index = 0; index < titles.Length; index++)
        {
            builder.AddBookmark(titles[index], pageIndexes[index]);
        }

        builder.Save(path);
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
            .AddChild("E4.01", child => child.ToPage(17).FitPage())
            .AddChild("E5.01", child => child.ToPage(19).FitPage()));
        builder.Save(path);
    }

    private static string StorePath()
    {
        return Path.Combine(Path.GetTempPath(), "csi-bookmark-select-" + Guid.NewGuid().ToString("N"), "ui.json");
    }

    private static void Delete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void DeleteStore(string storePath)
    {
        var directory = Path.GetDirectoryName(storePath);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}
