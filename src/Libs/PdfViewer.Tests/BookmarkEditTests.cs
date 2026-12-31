using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkEditTests
{
    [Fact]
    public void Buttons_disable_when_the_selection_has_no_valid_target()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.True(Enabled(window, "BookmarkRenameButton"));
            Assert.True(Enabled(window, "BookmarkDeleteButton"));
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.True(Enabled(window, "BookmarkSetDestinationButton"));

            Select(window, "Gamma");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.False(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));

            Select(window, "Beta");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            AssertNoContextMenu(window.CurrentBookmarkTree);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteEmpty, (window, _) =>
        {
            ShowBookmarks(window);
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.False(Enabled(window, "BookmarkRenameButton"));
            Assert.False(Enabled(window, "BookmarkDeleteButton"));
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.False(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.False(Enabled(window, "BookmarkSetDestinationButton"));
        });

        WithHost(WriteNested, (window, _) =>
        {
            ShowBookmarks(window);
            Select(window, "E2.01");
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));

            Select(window, "E3.01");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));
        });
    }

    [Fact]
    public void Second_edit_waits_until_the_first_outline_write_finishes()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "BookmarkNewButton");
            Assert.False(Enabled(window, "BookmarkNewButton"));
            Assert.False(Enabled(window, "BookmarkRenameButton"));
            Assert.False(Enabled(window, "BookmarkDeleteButton"));
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.False(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.False(Enabled(window, "BookmarkSetDestinationButton"));

            Click(window, "BookmarkDeleteButton");
            WaitSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], DiskTitles(path));

            Click(window, "BookmarkDeleteButton");
            WaitSelected(window, "Gamma");
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });
    }

    [Fact]
    public void Unrelated_persist_leaves_bookmark_edits_enabled_and_written()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "HighlightButton");
            ViewerTestHost.Until(() =>
            {
                var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                return highlight.Visibility == Visibility.Visible;
            });
            Select(window, "Beta");

            Click(window, "BookmarkRenameButton");
            var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
            var edit = Assert.IsType<TextBox>(item.Header);
            edit.Text = "Chapter";

            var bar = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
            var opacity = Assert.IsType<TextBox>(bar.FindName("OpacityBox"));
            opacity.Text = "40";
            opacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();

            var session = Assert.IsType<DocumentSession>(window.Session);
            Assert.False(session.IsWritingBookmarks);
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.True(Enabled(window, "BookmarkRenameButton"));
            Assert.True(Enabled(window, "BookmarkDeleteButton"));
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.True(Enabled(window, "BookmarkSetDestinationButton"));

            edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();
            WaitSelected(window, "Chapter");
            Assert.Equal(["Alpha", "Chapter", "Gamma"], DiskTitles(path));

            Click(window, "BookmarkMoveDownButton");
            WaitSelected(window, "Chapter");
            ViewerTestHost.Until(() =>
            {
                var titles = DiskTitles(path);
                return titles.Length == 3 && titles[0] == "Alpha" && titles[1] == "Gamma" && titles[2] == "Chapter";
            }, 10000);
            Assert.Equal(["Alpha", "Gamma", "Chapter"], DiskTitles(path));
        });
    }

    [Fact]
    public void New_writes_a_sibling_bookmark_for_the_current_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "BookmarkNewButton");
            WaitSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], DiskTitles(path));
            Assert.Equal(2, Disk(path)[2].Page);
            Assert.Null(Find(window.CurrentBookmarkTree, "Bookmark").ContextMenu);
        });

        WithHost(WriteEmpty, (window, path) =>
        {
            ShowBookmarks(window);
            Click(window, "NextPageButton");
            Click(window, "BookmarkNewButton");
            WaitSelected(window, "Bookmark");
            Assert.Equal(["Bookmark"], DiskTitles(path));
            Assert.Equal(2, Disk(path)[0].Page);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "E2.01");
            Click(window, "BookmarkNewButton");
            WaitSelected(window, "Bookmark");
            var sheets = Disk(path)[2];
            Assert.Equal(["E2.01", "Bookmark", "E3.01", "E4.01"], Titles(sheets.Children));
            Assert.Equal(8, sheets.Children[1].Page);
            Assert.Equal("Bookmark", Header(Find(window.CurrentBookmarkTree, "Sheets").Items[1]));
        });
    }

    [Fact]
    public void Rename_writes_the_selected_title_including_nested_items()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Rename(window, "Chapter");
            WaitSelected(window, "Chapter");
            Assert.Equal(["Alpha", "Chapter", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            AssertSelected(window, "E3.01");
            Rename(window, "Sheet three");
            WaitSelected(window, "Sheet three");
            Assert.Equal(["E2.01", "Sheet three", "E4.01"], Titles(Disk(path)[2].Children));
            AssertHighlighted(window, "Sheet three");
        });
    }

    [Fact]
    public void Delete_removes_the_selected_bookmark_and_its_subtree()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "BookmarkDeleteButton");
            WaitSelected(window, "Gamma");
            Assert.Equal(["Alpha", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Sheets");
            Click(window, "BookmarkDeleteButton");
            WaitSelected(window, "Index");
            Assert.Equal(["Cover", "Index"], DiskTitles(path));
            Assert.Empty(Disk(path)[1].Children);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            Click(window, "BookmarkDeleteButton");
            WaitSelected(window, "E4.01");
            Assert.Equal(["E2.01", "E4.01"], Titles(Disk(path)[2].Children));
            AssertHighlighted(window, "E4.01");
        });
    }

    [Fact]
    public void Move_up_and_down_reorder_siblings_including_nested_items()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            AssertSelected(window, "Beta");
            Click(window, "BookmarkMoveUpButton");
            WaitSelected(window, "Beta");
            ViewerTestHost.Until(() => Header(window.CurrentBookmarkTree.Items[0]) == "Beta", 10000);
            Assert.Equal(["Beta", "Alpha", "Gamma"], DiskTitles(path));

            Click(window, "BookmarkMoveDownButton");
            WaitSelected(window, "Beta");
            ViewerTestHost.Until(() => Header(window.CurrentBookmarkTree.Items[0]) == "Alpha", 10000);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            Click(window, "BookmarkMoveUpButton");
            WaitSelected(window, "E3.01");
            ViewerTestHost.Until(() => Header(Find(window.CurrentBookmarkTree, "Sheets").Items[0]) == "E3.01", 10000);
            Assert.Equal(["E3.01", "E2.01", "E4.01"], Titles(Disk(path)[2].Children));
            AssertHighlighted(window, "E3.01");

            Click(window, "BookmarkMoveDownButton");
            WaitSelected(window, "E3.01");
            ViewerTestHost.Until(() => Header(Find(window.CurrentBookmarkTree, "Sheets").Items[0]) == "E2.01", 10000);
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Disk(path)[2].Children));
        });
    }

    [Fact]
    public void Indent_and_outdent_change_nesting_and_write_the_outline()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "BookmarkIndentButton");
            ViewerTestHost.Until(() => window.CurrentBookmarkTree.Items.Count == 2 && Find(window.CurrentBookmarkTree, "Alpha").Items.Count == 1, 10000);
            WaitSelected(window, "Beta");
            Assert.Equal(["Alpha", "Gamma"], DiskTitles(path));
            Assert.Equal(["Beta"], Titles(Disk(path)[0].Children));
            ViewerTestHost.Until(() => Enabled(window, "BookmarkOutdentButton"));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));

            Click(window, "BookmarkOutdentButton");
            ViewerTestHost.Until(() => window.CurrentBookmarkTree.Items.Count == 3, 10000);
            WaitSelected(window, "Beta");
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.Empty(Disk(path)[0].Children);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            Click(window, "BookmarkIndentButton");
            WaitSelected(window, "E3.01");
            ViewerTestHost.Until(() => Find(window.CurrentBookmarkTree, "E2.01").Items.Count == 1, 10000);
            var sheets = Disk(path)[2];
            Assert.Equal(["E2.01", "E4.01"], Titles(sheets.Children));
            Assert.Equal(["E3.01"], Titles(sheets.Children[0].Children));
            AssertHighlighted(window, "E3.01");

            Click(window, "BookmarkOutdentButton");
            WaitSelected(window, "E3.01");
            ViewerTestHost.Until(() => Find(window.CurrentBookmarkTree, "Sheets").Items.Count == 3, 10000);
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Disk(path)[2].Children));
            Assert.Empty(Disk(path)[2].Children[0].Children);
            WaitSelected(window, "E3.01");
        });
    }

    [Fact]
    public void Set_destination_points_the_selected_bookmark_at_the_current_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            AssertSelected(window, "Alpha");
            Click(window, "BookmarkSetDestinationButton");
            WaitSelected(window, "Alpha");
            ViewerTestHost.Until(() => Find(window.CurrentBookmarkTree, "Alpha").Tag is 4, 10000);
            Assert.Equal(2, Disk(path)[1].Page);
            Assert.Equal(4, Disk(path)[0].Page);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Assert.Equal("8", PageText(window));
            Click(window, "NextPageButton");
            Assert.Equal("9", PageText(window));
            AssertSelected(window, "E2.01");
            Click(window, "BookmarkSetDestinationButton");
            WaitSelected(window, "E2.01");
            ViewerTestHost.Until(() => Find(window.CurrentBookmarkTree, "E2.01").Tag is 9, 10000);
            Assert.Equal(9, Disk(path)[2].Children[0].Page);
            Assert.Equal(14, Disk(path)[2].Children[1].Page);
            AssertHighlighted(window, "E2.01");
        });
    }

    [Fact]
    public void Nested_click_still_selects_the_child_on_the_first_click_after_an_edit()
    {
        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            AssertSelected(window, "E2.01");
            AssertHighlighted(window, "E2.01");
            ClickBookmark(window, "E3.01");
            Assert.Equal("14", PageText(window));
            AssertSelected(window, "E3.01");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            AssertHighlighted(window, "E3.01");
            Rename(window, "Third");
            WaitSelected(window, "Third");
            Assert.Equal("Third", Disk(path)[2].Children[1].Title);
            ClickBookmark(window, "E4.01");
            Assert.Equal("18", PageText(window));
            AssertSelected(window, "E4.01");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            AssertHighlighted(window, "E4.01");
        });
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-edit-" + Guid.NewGuid().ToString("N"), "ui.json");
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

    private static void Rename(SurfaceHostWindow window, string title)
    {
        Click(window, "BookmarkRenameButton");
        var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
        var edit = Assert.IsType<TextBox>(item.Header);
        edit.Text = title;
        edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
        window.UpdateLayout();
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
    }

    private static bool Enabled(SurfaceHostWindow window, string name)
    {
        return Assert.IsType<Button>(window.FindName(name)).IsEnabled;
    }

    private static void WaitSelected(SurfaceHostWindow window, string title)
    {
        ViewerTestHost.Until(() =>
        {
            try
            {
                var item = Find(window.CurrentBookmarkTree, title);
                return item.IsSelected && ReferenceEquals(item, window.CurrentBookmarkTree.SelectedItem);
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }, 10000);
        AssertSelected(window, title);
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
        return Titles(Disk(path));
    }

    private static string[] Titles(IReadOnlyList<PdfBookmark> bookmarks)
    {
        var titles = new string[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            titles[index] = bookmarks[index].Title;
        }

        return titles;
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
        var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(header.Background);
        Assert.Equal(SystemColors.HighlightColor, brush.Color);
    }

    private static void AssertNoContextMenu(ItemsControl parent)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            Assert.Null(item.ContextMenu);
            AssertNoContextMenu(item);
        }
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
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, index);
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

    private static void WriteEmpty(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(item => item.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Two", 72, 520, "Helvetica", 12))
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
