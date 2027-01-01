using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkPageDisplayTests
{
    [Fact]
    public void Toggle_defaults_off_and_the_page_column_is_collapsed()
    {
        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            ViewerTestHost.Until(() => window.IsLoaded);
            var toggle = Toggle(window);
            Assert.False(toggle.IsChecked);
            Assert.False(window.ShowBookmarkPages);
            Assert.Equal(Visibility.Collapsed, Column(window, "Alpha").Visibility);
            Assert.Equal(Visibility.Collapsed, Column(window, "Beta").Visibility);
            var off = TitleX(window, "Alpha");
            toggle.IsChecked = true;
            window.UpdateLayout();
            Assert.True(window.ShowBookmarkPages);
            Assert.Equal(Visibility.Visible, Column(window, "Alpha").Visibility);
            Assert.True(TitleX(window, "Alpha") > off);
            toggle.IsChecked = false;
            window.UpdateLayout();
            Assert.False(window.ShowBookmarkPages);
            Assert.Equal(Visibility.Collapsed, Column(window, "Alpha").Visibility);
            Assert.Equal(off, TitleX(window, "Alpha"));
        });
    }

    [Fact]
    public void Toggle_persists_on_and_off_across_a_host_reopen()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-page-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WriteFlat(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, path);
                    ShowBookmarks(window);
                    ViewerTestHost.Until(() => window.IsLoaded);
                    Toggle(window).IsChecked = true;
                    window.UpdateLayout();
                    ViewerTestHost.Until(() => Stored(storePath, "true"));
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }

                var reopened = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(reopened, path);
                    ShowBookmarks(reopened);
                    ViewerTestHost.Until(() => reopened.IsLoaded && Toggle(reopened).IsChecked == true);
                    Assert.True(reopened.ShowBookmarkPages);
                    Assert.Equal(Visibility.Visible, Column(reopened, "Alpha").Visibility);
                    Toggle(reopened).IsChecked = false;
                    reopened.UpdateLayout();
                    ViewerTestHost.Until(() => Stored(storePath, "false"));
                }
                finally
                {
                    reopened.Close();
                    ViewerTestHost.Await(reopened.PlacementSaved);
                }

                var again = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(again, path);
                    ShowBookmarks(again);
                    ViewerTestHost.Until(() => again.IsLoaded);
                    Assert.False(Toggle(again).IsChecked);
                    Assert.False(again.ShowBookmarkPages);
                    Assert.Equal(Visibility.Collapsed, Column(again, "Alpha").Visibility);
                }
                finally
                {
                    again.Close();
                    ViewerTestHost.Await(again.PlacementSaved);
                }
            });
        }
        finally
        {
            Delete(path, storePath);
        }
    }

    [Fact]
    public void Page_column_shows_flat_nested_and_missing_page_numbers()
    {
        WithHost(WriteNestedMissing, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Assert.Equal("1", PageNumber(window, "Cover"));
            Assert.Equal("4", PageNumber(window, "Index"));
            Assert.Equal("8", PageNumber(window, "Sheets"));
            Assert.Equal("8", PageNumber(window, "E2.01"));
            Assert.Equal("14", PageNumber(window, "E3.01"));
            Assert.Equal("—", PageNumber(window, "Notes"));
            Assert.Equal("Cover", Header(Find(window.CurrentBookmarkTree, "Cover")));
            Assert.Equal("Notes", Header(Find(window.CurrentBookmarkTree, "Notes")));
            Assert.False(IsOutOfOrder(window, "Notes"));
            Assert.False(IsOutOfOrder(window, "Cover"));
            Assert.False(IsOutOfOrder(window, "Index"));
        });

        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Assert.Equal("1", PageNumber(window, "Alpha"));
            Assert.Equal("2", PageNumber(window, "Beta"));
            Assert.Equal("3", PageNumber(window, "Gamma"));
        });
    }

    [Fact]
    public void Nested_out_of_order_pages_are_bold_and_red()
    {
        WithHost(WriteOutOfOrder, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Assert.False(IsOutOfOrder(window, "Cover"));
            Assert.False(IsOutOfOrder(window, "Parent"));
            Assert.False(IsOutOfOrder(window, "HighChild"));
            Assert.True(IsOutOfOrder(window, "LowChild"));
            Assert.True(IsOutOfOrder(window, "Later"));
            Assert.Equal("Cover", Header(Find(window.CurrentBookmarkTree, "Cover")));
            Assert.Equal(FontWeights.Normal, Title(window, "LowChild").FontWeight);
            Assert.Equal(FontWeights.Normal, Title(window, "Later").FontWeight);
        });
    }

    [Fact]
    public void Out_of_order_flags_update_after_move_set_destination_and_page_reorder()
    {
        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Assert.False(IsOutOfOrder(window, "Alpha"));
            Assert.False(IsOutOfOrder(window, "Beta"));
            Assert.False(IsOutOfOrder(window, "Gamma"));

            Select(window, "Gamma");
            Click(window, "BookmarkMoveUpButton");
            Assert.Equal(["Alpha", "Gamma", "Beta"], TreeTitles(window));
            Assert.False(IsOutOfOrder(window, "Alpha"));
            Assert.False(IsOutOfOrder(window, "Gamma"));
            Assert.True(IsOutOfOrder(window, "Beta"));

            Click(window, "BookmarkMoveDownButton");
            Assert.Equal(["Alpha", "Beta", "Gamma"], TreeTitles(window));
            Assert.False(IsOutOfOrder(window, "Beta"));
            Assert.False(IsOutOfOrder(window, "Gamma"));

            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Click(window, "BookmarkSetDestinationButton");
            Assert.Equal("4", PageNumber(window, "Alpha"));
            Assert.True(IsOutOfOrder(window, "Beta"));
            Assert.False(IsOutOfOrder(window, "Gamma"));
        });

        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Select(window, "Gamma");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            RightClick(window, "Alpha");
            SetToCurrentPage(window, "Alpha");
            Assert.Equal("4", PageNumber(window, "Alpha"));
            Assert.True(IsOutOfOrder(window, "Beta"));
        });

        WithHost(WriteDescending, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Assert.Equal("3", PageNumber(window, "High"));
            Assert.Equal("1", PageNumber(window, "Low"));
            Assert.True(IsOutOfOrder(window, "Low"));

            var list = window.CurrentPageList;
            var pages = Assert.IsType<PagesPanel>(window.Pages);
            ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            list.UpdateLayout();
            var start = SlotCenter(list, 2);
            pages.PointerDown(2, start);
            pages.PointerMove(DragPoint(start));
            var drop = InsertPoint(list, 0);
            pages.PointerMove(drop);
            pages.PointerUp(drop, inside: true);
            window.UpdateLayout();

            Assert.Equal(3, Session(window).IdentityAt(0));
            Assert.Equal("1", PageNumber(window, "High"));
            Assert.Equal("2", PageNumber(window, "Low"));
            Assert.False(IsOutOfOrder(window, "High"));
            Assert.False(IsOutOfOrder(window, "Low"));
        });
    }

    [Fact]
    public void Each_session_tree_keeps_out_of_order_flags_from_its_own_outline()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-page-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WriteOutOfOrder(firstPath);
            WriteFlat(secondPath);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, firstPath);
                    ShowBookmarks(window);
                    ShowPages(window);
                    Assert.True(IsOutOfOrder(window, "LowChild"));
                    Assert.True(IsOutOfOrder(window, "Later"));
                    Assert.False(IsOutOfOrder(window, "Cover"));

                    Open(window, secondPath);
                    ShowBookmarks(window);
                    ShowPages(window);
                    Assert.Equal("Alpha", Header(window.CurrentBookmarkTree.Items[0]!));
                    Assert.False(IsOutOfOrder(window, "Alpha"));
                    Assert.False(IsOutOfOrder(window, "Beta"));
                    Assert.False(IsOutOfOrder(window, "Gamma"));

                    var strip = DocumentPaneTabs.HostStrip(window);
                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Cover");
                    ShowBookmarks(window);
                    ShowPages(window);
                    Assert.True(IsOutOfOrder(window, "LowChild"));
                    Assert.True(IsOutOfOrder(window, "Later"));
                    Assert.False(IsOutOfOrder(window, "HighChild"));

                    DocumentPaneTabs.SelectTab(strip, 1);
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.Bookmarks[0].Title == "Alpha");
                    ShowBookmarks(window);
                    ShowPages(window);
                    Assert.False(IsOutOfOrder(window, "Alpha"));
                    Assert.False(IsOutOfOrder(window, "Beta"));
                    Assert.False(IsOutOfOrder(window, "Gamma"));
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
            if (File.Exists(firstPath))
            {
                File.Delete(firstPath);
            }

            if (File.Exists(secondPath))
            {
                File.Delete(secondPath);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Rename_keeps_the_page_column_and_header_text_helpers_return_the_title()
    {
        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Select(window, "Beta");
            Click(window, "BookmarkRenameButton");
            var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
            var header = Assert.IsType<BookmarkHeader>(item.Header);
            var edit = Assert.IsType<TextBox>(header.Editor);
            Assert.Equal("Beta", edit.Text);
            Assert.Equal("2", PageNumber(window, "Beta"));
            Assert.Equal(Visibility.Visible, Column(window, "Beta").Visibility);
            Assert.Equal("Beta", Header(item));
            edit.Text = "Chapter";
            edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();
            Assert.Equal("Chapter", Header(Find(window.CurrentBookmarkTree, "Chapter")));
            Assert.Equal("2", PageNumber(window, "Chapter"));
            Assert.Null(Assert.IsType<BookmarkHeader>(Find(window.CurrentBookmarkTree, "Chapter").Header).Editor);
        });
    }

    [Fact]
    public void Selected_item_keeps_highlight_colors_with_the_page_column_on()
    {
        WithHost(WriteOutOfOrder, (window, _) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Select(window, "LowChild");
            var item = Find(window.CurrentBookmarkTree, "LowChild");
            item.ApplyTemplate();
            item.UpdateLayout();
            var header = HeaderBorder(item);
            Assert.NotNull(header);
            var brush = Assert.IsType<SolidColorBrush>(header.Background);
            Assert.Equal(SystemColors.HighlightColor, brush.Color);
            Assert.True(IsOutOfOrder(window, "LowChild"));
            Assert.Equal("LowChild", Header(item));
        });
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-page-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            write(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    Open(window, path);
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
            Delete(path, storePath);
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

    private static void ShowPages(SurfaceHostWindow window)
    {
        ViewerTestHost.Until(() => window.IsLoaded);
        Toggle(window).IsChecked = true;
        window.UpdateLayout();
    }

    private static CheckBox Toggle(SurfaceHostWindow window)
    {
        return Assert.IsType<CheckBox>(window.FindName("BookmarkShowPageToggle"));
    }

    private static void Select(SurfaceHostWindow window, string title)
    {
        Find(window.CurrentBookmarkTree, title).IsSelected = true;
        window.UpdateLayout();
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
    }

    private static void RightClick(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        item.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Right)
        {
            RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent
        });
        item.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Right)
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
        Assert.Equal("Set to Current Page", items[0].Header);
        var menuItem = items[0];
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.IsOpen = false;
        window.UpdateLayout();
    }

    private static BookmarkHeader HeaderOf(SurfaceHostWindow window, string title)
    {
        return Assert.IsType<BookmarkHeader>(Find(window.CurrentBookmarkTree, title).Header);
    }

    private static FrameworkElement Column(SurfaceHostWindow window, string title)
    {
        return Assert.IsType<StackPanel>(Named(HeaderOf(window, title), BookmarkHeader.ColumnName));
    }

    private static TextBlock PageBlock(SurfaceHostWindow window, string title)
    {
        return Assert.IsType<TextBlock>(Named(HeaderOf(window, title), BookmarkHeader.PageName));
    }

    private static TextBlock Title(SurfaceHostWindow window, string title)
    {
        return Assert.IsType<TextBlock>(Named(HeaderOf(window, title), BookmarkHeader.TitleName));
    }

    private static FrameworkElement Named(DependencyObject root, string name)
    {
        return FindNamed(root, name) ?? throw new InvalidOperationException("The bookmark header has no '" + name + "'.");
    }

    private static FrameworkElement? FindNamed(DependencyObject root, string name)
    {
        if (root is FrameworkElement element && element.Name == name)
        {
            return element;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject node && FindNamed(node, name) is FrameworkElement found)
            {
                return found;
            }
        }

        return null;
    }

    private static string PageNumber(SurfaceHostWindow window, string title)
    {
        return PageBlock(window, title).Text;
    }

    private static bool IsOutOfOrder(SurfaceHostWindow window, string title)
    {
        var page = PageBlock(window, title);
        if (page.FontWeight != FontWeights.Bold)
        {
            return false;
        }

        var brush = Assert.IsType<SolidColorBrush>(page.Foreground);
        var expected = Assert.IsType<SolidColorBrush>(window.FindResource("App.BookmarkOutOfOrder"));
        return brush.Color == expected.Color;
    }

    private static double TitleX(SurfaceHostWindow window, string title)
    {
        var block = Title(window, title);
        block.UpdateLayout();
        return block.TranslatePoint(new Point(0, 0), window.CurrentBookmarkTree).X;
    }

    private static string[] TreeTitles(SurfaceHostWindow window)
    {
        var titles = new string[window.CurrentBookmarkTree.Items.Count];
        for (var index = 0; index < titles.Length; index++)
        {
            titles[index] = Header(window.CurrentBookmarkTree.Items[index]!);
        }

        return titles;
    }

    private static DocumentSession Session(SurfaceHostWindow window)
    {
        return Assert.IsType<DocumentSession>(window.Session);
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

    private static Point SlotCenter(ListBox list, int index)
    {
        var wrap = Assert.IsType<WrapPanel>(ThumbnailWrapLayout.Find(list));
        var slot = ThumbnailInsert.Slot(ThumbnailWrapLayout.Read(list, wrap), index);
        return wrap.TranslatePoint(new Point(slot.X + (slot.Width / 2), slot.Y + (slot.Height / 2)), list);
    }

    private static Point InsertPoint(ListBox list, int insertionIndex)
    {
        var wrap = Assert.IsType<WrapPanel>(ThumbnailWrapLayout.Find(list));
        var layout = ThumbnailWrapLayout.Read(list, wrap);
        var slot = ThumbnailInsert.Slot(layout, Math.Max(insertionIndex, 0));
        return wrap.TranslatePoint(new Point(slot.X + 2, slot.Y + (slot.Height / 2)), list);
    }

    private static Point DragPoint(Point start)
    {
        return new Point(
            start.X + SystemParameters.MinimumHorizontalDragDistance + 1,
            start.Y + SystemParameters.MinimumVerticalDragDistance + 1);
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

    private static void WriteDescending(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(item => item.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Two", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Three", 72, 520, "Helvetica", 12))
            .AddBookmark("High", 2)
            .AddBookmark("Low", 0)
            .Save(path);
    }

    private static void WriteNestedMissing(string path)
    {
        WriteOutlinePdf(
            path,
            20,
            [
                new OutlineSpec("Cover", 0, []),
                new OutlineSpec("Index", 3, []),
                new OutlineSpec("Sheets", 7,
                [
                    new OutlineSpec("E2.01", 7, []),
                    new OutlineSpec("E3.01", 13, [])
                ]),
                new OutlineSpec("Notes", null, [])
            ]);
    }

    private static void WriteOutOfOrder(string path)
    {
        WriteOutlinePdf(
            path,
            20,
            [
                new OutlineSpec("Cover", 0, []),
                new OutlineSpec("Parent", 4,
                [
                    new OutlineSpec("HighChild", 7, []),
                    new OutlineSpec("LowChild", 3, [])
                ]),
                new OutlineSpec("Later", 2, [])
            ]);
    }

    private static bool Stored(string storePath, string value)
    {
        if (!File.Exists(storePath))
        {
            return false;
        }

        try
        {
            return File.ReadAllText(storePath).Contains("\"" + BookmarkShowPage.Key + "\":\"" + value + "\"", StringComparison.Ordinal);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static void WriteOutlinePdf(string path, int pages, OutlineSpec[] roots)
    {
        var objects = new List<string>
        {
            string.Empty,
            "<< /Type /Catalog /Pages 2 0 R /Outlines 3 0 R >>",
            string.Empty,
            "<< /Type /Outlines /Count " + Count(roots) + " >>"
        };
        var pageIds = new int[pages];
        for (var index = 0; index < pages; index++)
        {
            pageIds[index] = objects.Count;
            objects.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents " + (objects.Count + 1) + " 0 R /Resources << >> >>");
            var label = "Page " + (index + 1);
            objects.Add("<< /Length " + (label.Length + 32) + " >>\nstream\nBT /F1 12 Tf 72 520 Td (" + label + ") Tj ET\nendstream");
        }

        objects[2] = "<< /Type /Pages /Kids [" + string.Join(" ", pageIds.Select(id => id + " 0 R")) + "] /Count " + pages + " >>";
        var outlineIds = new List<int>();
        WriteOutlines(objects, roots, 3, pageIds, outlineIds);
        if (outlineIds.Count > 0)
        {
            objects[3] = "<< /Type /Outlines /First " + outlineIds[0] + " 0 R /Last " + outlineIds[^1] + " 0 R /Count " + Count(roots) + " >>";
        }

        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var writer = new StreamWriter(stream, System.Text.Encoding.ASCII);
        writer.Write("%PDF-1.4\n");
        var offsets = new long[objects.Count];
        for (var id = 1; id < objects.Count; id++)
        {
            writer.Flush();
            offsets[id] = stream.Position;
            writer.Write(id + " 0 obj\n" + objects[id] + "\nendobj\n");
        }

        writer.Flush();
        var xref = stream.Position;
        writer.Write("xref\n0 " + objects.Count + "\n");
        writer.Write("0000000000 65535 f \n");
        for (var id = 1; id < objects.Count; id++)
        {
            writer.Write(offsets[id].ToString("D10") + " 00000 n \n");
        }

        writer.Write("trailer\n<< /Size " + objects.Count + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
    }

    private static void WriteOutlines(
        List<string> objects,
        OutlineSpec[] items,
        int parent,
        int[] pageIds,
        List<int> siblingIds)
    {
        var ids = new int[items.Length];
        for (var index = 0; index < items.Length; index++)
        {
            ids[index] = objects.Count;
            objects.Add(string.Empty);
            siblingIds.Add(ids[index]);
        }

        for (var index = 0; index < items.Length; index++)
        {
            var spec = items[index];
            var childIds = new List<int>();
            WriteOutlines(objects, spec.Children, ids[index], pageIds, childIds);
            var body = "<< /Title (" + spec.Title + ") /Parent " + parent + " 0 R";
            if (index > 0)
            {
                body += " /Prev " + ids[index - 1] + " 0 R";
            }

            if (index < items.Length - 1)
            {
                body += " /Next " + ids[index + 1] + " 0 R";
            }

            if (childIds.Count > 0)
            {
                body += " /First " + childIds[0] + " 0 R /Last " + childIds[^1] + " 0 R /Count " + Count(spec.Children);
            }

            if (spec.Page is int page)
            {
                body += " /Dest [" + pageIds[page] + " 0 R /Fit]";
            }

            objects[ids[index]] = body + " >>";
        }
    }

    private static int Count(OutlineSpec[] items)
    {
        var count = items.Length;
        foreach (var item in items)
        {
            count += Count(item.Children);
        }

        return count;
    }

    private static void Delete(string path, string storePath)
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

    private sealed record OutlineSpec(string Title, int? Page, OutlineSpec[] Children);
}
