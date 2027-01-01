using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkMovePageTests
{
    [Fact]
    public void Move_before_and_after_forward_and_backward_including_the_first_and_last_page()
    {
        Move("One", after: false, "4", [2, 3, 1, 4], "One", 3);
        Move("One", after: true, "4", [2, 3, 4, 1], "One", 4);
        Move("Four", after: false, "1", [4, 1, 2, 3], "Four", 1);
        Move("Four", after: true, "1", [1, 4, 2, 3], "Four", 2);
        Move("Three", after: false, "1", [3, 1, 2, 4], "Three", 1);
        Move("Two", after: true, "4", [1, 3, 4, 2], "Two", 4);
    }

    [Fact]
    public void Bookmarks_keep_the_same_content_and_out_of_order_flags_update()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            ShowPages(window);
            Select(window, "One");
            var before = Hash(path);
            Assert.False(Session(window).IsDirty);
            RightClick(window, "One");
            AssertSelected(window, "One");
            MovePage(window, "One", after: true, "4");
            AssertSelected(window, "One");
            AssertOrder(window, [2, 3, 4, 1]);
            AssertContent(window, "One", "One");
            AssertContent(window, "Two", "Two");
            AssertContent(window, "Three", "Three");
            AssertContent(window, "Four", "Four");
            Assert.Equal("4", PageNumber(window, "One"));
            Assert.Equal("1", PageNumber(window, "Two"));
            Assert.True(IsOutOfOrder(window, "Two"));
            Assert.False(IsOutOfOrder(window, "One"));
            AssertThumbs(window);
            Assert.True(Session(window).IsDirty);
            Assert.Equal(before, Hash(path));
            Assert.Equal("4", PageText(window));

            Save(window);
            using var loaded = new DocumentSession();
            ViewerTestHost.Open(loaded, path);
            Assert.Equal("One", Text(loaded, loaded.IdentityAt(FindBookmark(loaded.Bookmarks, "One").Page!.Value - 1)));
            Assert.Equal("Two", Text(loaded, loaded.IdentityAt(FindBookmark(loaded.Bookmarks, "Two").Page!.Value - 1)));
        });
    }

    [Fact]
    public void Save_then_reopen_shows_the_saved_outline_on_the_same_content()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            MovePage(window, "Four", after: false, "1");
            AssertOrder(window, [4, 1, 2, 3]);
            Save(window);

            using var loaded = new DocumentSession();
            ViewerTestHost.Open(loaded, path);
            Assert.Equal("Four", Text(loaded, loaded.IdentityAt(FindBookmark(loaded.Bookmarks, "Four").Page!.Value - 1)));
            Assert.Equal("One", Text(loaded, loaded.IdentityAt(FindBookmark(loaded.Bookmarks, "One").Page!.Value - 1)));
            Assert.Equal("Four", Text(loaded, loaded.IdentityAt(0)));
            Assert.Equal("One", Text(loaded, loaded.IdentityAt(1)));
            Assert.Equal("Two", Text(loaded, loaded.IdentityAt(2)));
            Assert.Equal("Three", Text(loaded, loaded.IdentityAt(3)));
        });
    }

    [Fact]
    public void Invalid_input_reports_and_leaves_order_outline_and_dirty_unchanged()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var before = Hash(path);
            AssertInvalid(window, path, before, "Two", after: true, "Two", PageMovePlacement.NotNumericMessage);
            AssertInvalid(window, path, before, "Two", after: false, "0", PageMovePlacement.OutOfRangeMessage(4));
            AssertInvalid(window, path, before, "Two", after: true, "9", PageMovePlacement.OutOfRangeMessage(4));
            AssertInvalid(window, path, before, "Two", after: false, "2", PageMovePlacement.SamePageMessage);
            AssertInvalid(window, path, before, "Two", after: false, "3", PageMovePlacement.NoOpMessage);
            AssertInvalid(window, path, before, "Two", after: true, "1", PageMovePlacement.NoOpMessage);
        });

        WithHost(WriteMissing, (window, path) =>
        {
            ShowBookmarks(window);
            var item = Find(window.CurrentBookmarkTree, "Notes");
            var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
            menu.PlacementTarget = item;
            menu.IsOpen = true;
            window.UpdateLayout();
            var move = Menu(menu, "Move page…");
            Assert.False(move.IsEnabled);
            move.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.IsOpen = false;
            Assert.False(Session(window).IsDirty);
            Assert.Equal(Hash(path), Hash(path));
            window.Dispatcher.BeginInvoke(() =>
            {
                var dialog = WaitDialog(window);
                dialog.PageText.Text = "1";
                dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            window.MovePageFromItem(item);
            Assert.Equal(PageMovePlacement.NoPageMessage, Fault(window));
            Assert.False(Session(window).IsDirty);
            AssertOrder(window, [1, 2, 3, 4]);
        });
    }

    [Fact]
    public void Thumbnail_drag_then_save_reopens_with_the_same_order_as_the_dialog_path()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var list = window.CurrentPageList;
            var pages = Assert.IsType<PagesPanel>(window.Pages);
            ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            list.UpdateLayout();
            var start = SlotCenter(list, 3);
            pages.PointerDown(3, start);
            pages.PointerMove(DragPoint(start));
            var drop = InsertPoint(list, 0);
            pages.PointerMove(drop);
            pages.PointerUp(drop, inside: true);
            window.UpdateLayout();
            AssertOrder(window, [4, 1, 2, 3]);
            Assert.Equal(1, FindBookmark(Memory(window), "Four").Page);
            Save(window);

            using var loaded = new DocumentSession();
            ViewerTestHost.Open(loaded, path);
            Assert.Equal("Four", Text(loaded, 1));
            Assert.Equal("One", Text(loaded, 2));
            Assert.Equal("Two", Text(loaded, 3));
            Assert.Equal("Three", Text(loaded, 4));
            Assert.Equal(1, FindBookmark(loaded.Bookmarks, "Four").Page);
            Assert.Equal(2, FindBookmark(loaded.Bookmarks, "One").Page);
            Assert.Equal(3, FindBookmark(loaded.Bookmarks, "Two").Page);
            Assert.Equal(4, FindBookmark(loaded.Bookmarks, "Three").Page);
        });
    }

    [Fact]
    public void Save_without_a_reorder_leaves_identities_and_the_host_selection_untouched()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Two");
            Assert.Equal("2", PageText(window));
            Session(window).Page(2).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
            Assert.True(Session(window).IsDirty);
            var before = Hash(path);
            Save(window);
            AssertOrder(window, [1, 2, 3, 4]);
            AssertSelected(window, "Two");
            Assert.Equal("2", PageText(window));
            Assert.NotEqual(before, Hash(path));
        });
    }

    [Fact]
    public void Markup_on_a_moved_page_survives_save_and_reopen()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Session(window).Page(2).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
            MovePage(window, "Two", after: true, "4");
            Assert.Equal(4, FindBookmark(Memory(window), "Two").Page);
            Save(window);
            Assert.Contains(
                SurfaceMarkupFile.Read(File.ReadAllBytes(path)),
                item => item.Page == 4 && item.Markup is HighlightMarkup);

            using var loaded = new DocumentSession();
            ViewerTestHost.Open(loaded, path);
            Assert.Equal("Two", Text(loaded, 4));
            Assert.IsType<HighlightMarkup>(Assert.Single(loaded.Page(4).Layer.Items));
        });
    }

    [Fact]
    public void Reordered_save_in_a_split_restores_the_page_in_both_panes()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Two");
            Assert.Equal("2", PageText(window));
            Click(window, "SplitVerticalButton");
            var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
            ViewerTestHost.Until(() => grid.Children.Count == 3);
            window.UpdateLayout();
            MovePage(window, "Four", after: false, "1");
            Assert.Equal("3", PageText(window));
            Save(window);
            Assert.Equal("3", PageText(window));
            Assert.Equal("Two", Text(Session(window), Session(window).IdentityAt(2)));

            var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
            second.Focus();
            window.UpdateLayout();
            ViewerTestHost.Until(() => PageText(window) == "3");
            Assert.Equal("3", PageText(window));
            Assert.Equal("Two", Text(Session(window), Session(window).IdentityAt(2)));
        });
    }

    [Fact]
    public void Closed_host_is_not_invoked_by_a_reordered_save_on_the_session()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-move-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WriteFlat(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                DocumentSession? session = null;
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session is DocumentSession opened && opened.PageCount > 0, 10000);
                    window.UpdateLayout();
                    ShowBookmarks(window);
                    MovePage(window, "Four", after: false, "1");
                    session = Session(window);
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
                finally
                {
                    if (window.IsVisible)
                    {
                        window.Close();
                        ViewerTestHost.Await(window.PlacementSaved);
                    }
                }

                Assert.NotNull(session);
                var fault = Record.Exception(() => ViewerTestHost.Await(session.SaveAsync()));
                Assert.True(fault is null or ObjectDisposedException);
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

    [Fact]
    public void Reordered_save_keeps_the_toggled_vector_mode()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var session = Session(window);
            ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered, 10000);
            var before = session.VectorMode;
            session.ToggleVectorMode();
            Assert.Equal(!before, session.VectorMode);
            MovePage(window, "Four", after: false, "1");
            Save(window);
            Assert.Equal(!before, session.VectorMode);
            var shown = int.Parse(PageText(window));
            ViewerTestHost.Until(() => session.Pages.ContainsKey(shown) && session.Pages[shown].IsRendered, 10000);
            Assert.Equal(!session.VectorMode, session.Pages[shown].IsBitmap);
            Assert.Equal("Four", Text(session, session.IdentityAt(0)));
        });
    }

    [Fact]
    public void Right_click_move_page_does_not_change_the_tree_selection()
    {
        WithHost(WriteFlat, (window, _) =>
        {
            ShowBookmarks(window);
            Select(window, "Two");
            RightClick(window, "Four");
            AssertSelected(window, "Two");
            Assert.False(Find(window.CurrentBookmarkTree, "Four").IsSelected);
            MovePage(window, "Four", after: false, "1");
            Assert.Equal(["One", "Two", "Three", "Four"], TreeTitles(window));
        });
    }

    [Fact]
    public void Nested_first_click_and_set_to_current_page_still_work_after_the_menu_gains_move_page()
    {
        WithHost(WriteNested, (window, _) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Assert.Equal("8", PageText(window));
            AssertSelected(window, "E2.01");
            Click(window, "NextPageButton");
            RightClick(window, "E3.01");
            AssertSelected(window, "E2.01");
            SetToCurrentPage(window, "E3.01");
            AssertSelected(window, "E2.01");
            Assert.Equal(9, FindBookmark(Memory(window), "E3.01").Page);
            ClickBookmark(window, "E3.01");
            AssertSelected(window, "E3.01");
            AssertNoGoToBookmark(window.CurrentBookmarkTree);
        });
    }

    private static void Move(string title, bool after, string target, int[] order, string contentTitle, int contentPage)
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var before = Hash(path);
            MovePage(window, title, after, target);
            AssertOrder(window, order);
            AssertContent(window, contentTitle, contentTitle);
            Assert.Equal(contentPage, FindBookmark(Memory(window), contentTitle).Page);
            AssertThumbs(window);
            Assert.True(Session(window).IsDirty);
            Assert.Equal(before, Hash(path));
        });
    }

    private static void AssertInvalid(
        SurfaceHostWindow window,
        string path,
        string hash,
        string title,
        bool after,
        string target,
        string message)
    {
        var pages = Titles(Memory(window));
        MovePage(window, title, after, target);
        Assert.Equal(message, Fault(window));
        Assert.Equal(pages, Titles(Memory(window)));
        AssertOrder(window, [1, 2, 3, 4]);
        Assert.False(Session(window).IsDirty);
        Assert.Equal(hash, Hash(path));
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-move-" + Guid.NewGuid().ToString("N"), "ui.json");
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

    private static void ShowPages(SurfaceHostWindow window)
    {
        window.ShowBookmarkPages = true;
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
        System.Windows.Input.Keyboard.Focus(item);
        item.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        });
        item.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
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

    private static void MovePage(SurfaceHostWindow window, string title, bool after, string target)
    {
        window.Dispatcher.BeginInvoke(() => AcceptMove(window, after, target));
        var item = Find(window.CurrentBookmarkTree, title);
        var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
        menu.PlacementTarget = item;
        menu.IsOpen = true;
        window.UpdateLayout();
        var move = Menu(menu, "Move page…");
        Assert.True(move.IsEnabled);
        move.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.IsOpen = false;
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
    }

    private static void AcceptMove(SurfaceHostWindow owner, bool after, string target)
    {
        var dialog = WaitDialog(owner);
        if (after)
        {
            dialog.AfterChoice.IsChecked = true;
        }
        else
        {
            dialog.BeforeChoice.IsChecked = true;
        }

        dialog.PageText.Text = target;
        dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void SetToCurrentPage(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
        menu.PlacementTarget = item;
        menu.IsOpen = true;
        window.UpdateLayout();
        Menu(menu, "Set to Current Page").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.IsOpen = false;
        window.UpdateLayout();
    }

    private static MovePageDialog WaitDialog(SurfaceHostWindow owner)
    {
        MovePageDialog? dialog = null;
        ViewerTestHost.Until(() => (dialog = FindDialog(owner)) is not null, 10000);
        return dialog!;
    }

    private static MovePageDialog? FindDialog(SurfaceHostWindow owner)
    {
        foreach (Window window in owner.OwnedWindows)
        {
            if (window is MovePageDialog dialog)
            {
                return dialog;
            }
        }

        return null;
    }

    private static MenuItem Menu(ContextMenu menu, string header)
    {
        foreach (var item in menu.Items.OfType<MenuItem>())
        {
            if (Equals(item.Header, header))
            {
                return item;
            }
        }

        throw new InvalidOperationException("The menu has no " + header + " item.");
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

    private static void AssertOrder(SurfaceHostWindow window, int[] identities)
    {
        var session = Session(window);
        for (var index = 0; index < identities.Length; index++)
        {
            Assert.Equal(identities[index], session.IdentityAt(index));
        }
    }

    private static void AssertThumbs(SurfaceHostWindow window)
    {
        var session = Session(window);
        var list = window.CurrentPageList;
        Assert.Equal(session.PageCount, list.Items.Count);
        for (var index = 0; index < session.PageCount; index++)
        {
            var thumb = Assert.IsType<PageThumbnail>(list.Items[index]);
            Assert.Equal(session.IdentityAt(index), thumb.Identity);
            Assert.Equal(index + 1, thumb.Number);
        }
    }

    private static void AssertContent(SurfaceHostWindow window, string title, string text)
    {
        var session = Session(window);
        var bookmark = FindBookmark(session.Bookmarks, title);
        Assert.Equal(text, Text(session, session.IdentityAt(bookmark.Page!.Value - 1)));
        Assert.Equal(bookmark.Page, Find(window.CurrentBookmarkTree, title).Tag);
    }

    private static string Text(DocumentSession session, int identity)
    {
        var fragments = ViewerTestHost.Await(session.FragmentsAsync(identity));
        return Assert.Single(fragments).Text;
    }

    private static void AssertSelected(SurfaceHostWindow window, string title)
    {
        var tree = window.CurrentBookmarkTree;
        var item = Find(tree, title);
        Assert.True(item.IsSelected);
        Assert.Same(item, tree.SelectedItem);
    }

    private static void AssertNoGoToBookmark(ItemsControl parent)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
            Assert.DoesNotContain(menu.Items.OfType<MenuItem>(), menuItem => Equals(menuItem.Header, "Go to bookmark"));
            Assert.Contains(menu.Items.OfType<MenuItem>(), menuItem => Equals(menuItem.Header, "Move page…"));
            AssertNoGoToBookmark(item);
        }
    }

    private static string Fault(SurfaceHostWindow window)
    {
        return Assert.IsType<TextBlock>(window.FindName("Fault")).Text;
    }

    private static string PageText(SurfaceHostWindow window)
    {
        return Assert.IsType<TextBox>(window.FindName("PageField")).Text;
    }

    private static string PageNumber(SurfaceHostWindow window, string title)
    {
        var header = Assert.IsType<BookmarkHeader>(Find(window.CurrentBookmarkTree, title).Header);
        return Assert.IsType<TextBlock>(Named(header, BookmarkHeader.PageName)).Text;
    }

    private static bool IsOutOfOrder(SurfaceHostWindow window, string title)
    {
        var header = Assert.IsType<BookmarkHeader>(Find(window.CurrentBookmarkTree, title).Header);
        var page = Assert.IsType<TextBlock>(Named(header, BookmarkHeader.PageName));
        if (page.FontWeight != FontWeights.Bold)
        {
            return false;
        }

        var brush = Assert.IsType<SolidColorBrush>(page.Foreground);
        var expected = Assert.IsType<SolidColorBrush>(window.FindResource("App.BookmarkOutOfOrder"));
        return brush.Color == expected.Color;
    }

    private static FrameworkElement Named(DependencyObject root, string name)
    {
        if (root is FrameworkElement element && element.Name == name)
        {
            return element;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject node && TryNamed(node, name) is FrameworkElement found)
            {
                return found;
            }
        }

        throw new InvalidOperationException("The bookmark header has no '" + name + "'.");
    }

    private static FrameworkElement? TryNamed(DependencyObject root, string name)
    {
        if (root is FrameworkElement element && element.Name == name)
        {
            return element;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject node && TryNamed(node, name) is FrameworkElement found)
            {
                return found;
            }
        }

        return null;
    }

    private static string[] TreeTitles(SurfaceHostWindow window)
    {
        var titles = new string[window.CurrentBookmarkTree.Items.Count];
        for (var index = 0; index < titles.Length; index++)
        {
            titles[index] = FindTitle(window.CurrentBookmarkTree.Items[index]!);
        }

        return titles;
    }

    private static string FindTitle(object entry)
    {
        return Assert.IsType<TreeViewItem>(entry).Header?.ToString() ?? string.Empty;
    }

    private static string[] Titles(IReadOnlyList<PdfBookmark> bookmarks)
    {
        var titles = new string[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            titles[index] = bookmarks[index].Title + ":" + bookmarks[index].Page;
        }

        return titles;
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
            }
        }

        throw new InvalidOperationException("Bookmark '" + title + "' is not in the tree.");
    }

    private static TreeViewItem Find(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (FindTitle(item) == title)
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
            if (FindTitle(item) == title)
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

    private static string Hash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Convert.ToHexString(SHA256.HashData(stream));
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
            .AddBookmark("One", 0)
            .AddBookmark("Two", 1)
            .AddBookmark("Three", 2)
            .AddBookmark("Four", 3)
            .Save(path);
    }

    private static void WriteMissing(string path)
    {
        WriteFlat(path);
        ViewerTestHost.RunSta(() =>
        {
            using var session = new DocumentSession();
            ViewerTestHost.Open(session, path);
            var bookmarks = new List<PdfBookmark>(session.Bookmarks)
            {
                new("Notes", null, [])
            };
            session.SetBookmarks(bookmarks);
            ViewerTestHost.Await(session.SaveAsync());
        });
    }

    private static void WriteNested(string path)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 1; page <= 20; page++)
        {
            var number = page;
            builder.AddPage(item => item.AddText("Page " + number, 72, 520, "Helvetica", 12));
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
