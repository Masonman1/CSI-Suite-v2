using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class PageReorderHostTests
{
    [Fact]
    public void Drag_reorders_pages_and_keeps_the_current_identity_selected()
    {
        RunHost(3, (window, list, session, pages) =>
        {
            ViewerTestHost.Until(() => HasImages(list, 3), 10000);
            var firstImage = Assert.IsType<PageThumbnail>(FindThumb(list, 1)).Image;
            var thirdImage = Assert.IsType<PageThumbnail>(FindThumb(list, 3)).Image;
            Assert.NotNull(firstImage);
            Assert.NotNull(thirdImage);
            session.Views.Write(new PageViewState(1, 1.25, new Point(12, 18)));

            var start = SlotCenter(list, 2);
            pages.PointerDown(2, start);
            pages.PointerMove(DragPoint(start));
            Assert.True(pages.Dragging);
            Assert.True(pages.Ghost.IsOpen);
            Assert.Equal(ThemeOpacity(window, "App.ThumbGhostOpacity"), Assert.IsType<Border>(pages.Ghost.Child).Opacity);
            var source = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(2));
            Assert.Equal(ThemeOpacity(window, "App.ThumbSourceOpacity"), source.Opacity);
            Assert.NotNull(pages.Bar);

            var drop = InsertPoint(list, 0);
            pages.PointerMove(drop);
            Assert.Equal(0, pages.InsertionIndex);
            pages.PointerUp(drop, inside: true);

            Assert.False(pages.Dragging);
            Assert.False(pages.Ghost.IsOpen);
            Assert.Equal(3, session.IdentityAt(0));
            Assert.Equal(1, session.IdentityAt(1));
            Assert.Equal(2, session.IdentityAt(2));
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
            Assert.Equal(2, Assert.IsType<PageThumbnail>(list.Items[1]).Number);
            Assert.Equal(3, Assert.IsType<PageThumbnail>(list.Items[2]).Number);
            Assert.Equal(3, Assert.IsType<PageThumbnail>(list.Items[0]).Identity);
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[1]).Identity);
            Assert.Equal(2, Assert.IsType<PageThumbnail>(list.Items[2]).Identity);
            Assert.Same(thirdImage, Assert.IsType<PageThumbnail>(list.Items[0]).Image);
            Assert.Same(firstImage, Assert.IsType<PageThumbnail>(list.Items[1]).Image);
            Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
            Assert.Equal(1, list.SelectedIndex);
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.SelectedItem).Identity);
            Assert.Equal(2, Assert.IsType<PageThumbnail>(list.SelectedItem).Number);
            Assert.True(session.Views.TryGet(1, out var saved));
            Assert.Equal(1.25, saved.Scale);
            Assert.Equal(1, source.Opacity);
        });
    }

    [Fact]
    public void Same_index_escape_and_drop_outside_leave_order_unchanged()
    {
        RunHost(3, (window, list, session, pages) =>
        {
            var start = SlotCenter(list, 1);
            pages.PointerDown(1, start);
            pages.PointerMove(DragPoint(start));
            Assert.True(pages.Dragging);
            pages.PointerMove(start);
            pages.PointerUp(start, inside: true);
            Assert.Equal(new[] { 1, 2, 3 }, Identities(session));
            Assert.False(pages.Ghost.IsOpen);

            pages.PointerDown(0, SlotCenter(list, 0));
            pages.PointerMove(DragPoint(SlotCenter(list, 0)));
            Assert.True(pages.Dragging);
            RaiseEscape(window);
            Assert.Equal(new[] { 1, 2, 3 }, Identities(session));
            Assert.False(pages.Dragging);
            Assert.False(pages.Ghost.IsOpen);

            pages.PointerDown(2, SlotCenter(list, 2));
            pages.PointerMove(DragPoint(SlotCenter(list, 2)));
            pages.PointerMove(InsertPoint(list, 0));
            pages.PointerUp(new Point(-20, -20), inside: false);
            Assert.Equal(new[] { 1, 2, 3 }, Identities(session));
            Assert.False(pages.Ghost.IsOpen);
            Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
        });
    }

    [Fact]
    public void Single_page_drop_is_a_noop()
    {
        RunHost(1, (_, list, session, pages) =>
        {
            var start = SlotCenter(list, 0);
            pages.PointerDown(0, start);
            pages.PointerMove(DragPoint(start));
            pages.PointerUp(start, inside: true);
            Assert.Equal(1, session.IdentityAt(0));
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
            Assert.False(pages.Ghost.IsOpen);
        });
    }

    [Fact]
    public void Multi_column_drop_uses_one_linear_insertion_index()
    {
        RunHost(4, (window, list, session, pages) =>
        {
            var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
            var thumbWidth = Assert.IsType<double>(window.FindResource("App.ThumbWidth"));
            var gap = Assert.IsType<double>(window.FindResource("App.ThumbGap"));
            WidenUntil(window, pane, list, 2, thumbWidth, gap);
            var wrap = FindWrap(list);
            Assert.Equal(2, wrap.ReadLayout().Columns);

            var start = SlotCenter(list, 3);
            pages.PointerDown(3, start);
            pages.PointerMove(DragPoint(start));
            var drop = InsertPoint(list, 1);
            pages.PointerMove(drop);
            Assert.Equal(1, pages.InsertionIndex);
            pages.PointerUp(drop, inside: true);
            Assert.Equal(new[] { 1, 4, 2, 3 }, Identities(session));
            Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
            Assert.Equal(0, list.SelectedIndex);
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
            Assert.Equal(2, Assert.IsType<PageThumbnail>(list.Items[1]).Number);
            Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Identity);
            Assert.Equal(4, Assert.IsType<PageThumbnail>(list.Items[1]).Identity);
        });
    }

    [Fact]
    public void Bookmark_still_opens_the_same_page_after_reorder()
    {
        RunHost(3, (window, list, session, pages) =>
        {
            var tree = Assert.IsType<TreeView>(window.FindName("BookmarkTree"));
            var bookmark = Assert.IsType<TreeViewItem>(Assert.Single(tree.Items));
            Assert.Equal(2, session.Bookmarks[0].Page);

            var start = SlotCenter(list, 2);
            pages.PointerDown(2, start);
            pages.PointerMove(DragPoint(start));
            var drop = InsertPoint(list, 0);
            pages.PointerMove(drop);
            pages.PointerUp(drop, inside: true);

            Assert.Equal(3, session.Bookmarks[0].Page);
            bookmark = Assert.IsType<TreeViewItem>(Assert.Single(tree.Items));
            bookmark.IsSelected = true;
            Assert.Equal("3", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
            Assert.Equal(2, Assert.IsType<PageThumbnail>(list.SelectedItem).Identity);
            Assert.Equal(2, session.IdentityAt(2));
        }, bookmarkPage: 1);
    }

    [Fact]
    public void Drop_inserts_pdf_pages_and_keeps_the_current_identity_selected()
    {
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Four", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Five", 72, 520, "Helvetica", 12))
                .AddBookmark("Imported", 0)
                .Save(extra);
            RunHost(3, (window, list, session, pages) =>
            {
                ViewerTestHost.Until(() => HasImages(list, 3), 10000);
                var firstImage = Assert.IsType<PageThumbnail>(FindThumb(list, 1)).Image;
                Assert.NotNull(firstImage);
                session.Views.Write(new PageViewState(1, 1.25, new Point(12, 18)));

                var drop = InsertPoint(list, 1);
                pages.FileOver(drop, [extra]);
                Assert.True(pages.Dragging);
                Assert.False(pages.Ghost.IsOpen);
                Assert.Equal(1, pages.InsertionIndex);
                Assert.NotNull(pages.Bar);
                var source = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal(1, source.Opacity);

                ViewerTestHost.Await(pages.FileDrop(drop, [extra], inside: true));

                Assert.False(pages.Dragging);
                Assert.Equal(5, session.PageCount);
                Assert.Equal(new[] { 1, 4, 5, 2, 3 }, Identities(session));
                Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
                Assert.Equal(2, Assert.IsType<PageThumbnail>(list.Items[1]).Number);
                Assert.Equal(5, Assert.IsType<PageThumbnail>(list.Items[4]).Number);
                Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Identity);
                Assert.Equal(4, Assert.IsType<PageThumbnail>(list.Items[1]).Identity);
                Assert.Same(firstImage, Assert.IsType<PageThumbnail>(list.Items[0]).Image);
                Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                Assert.Equal("/ 5", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                Assert.Equal(0, list.SelectedIndex);
                Assert.Equal(1, Assert.IsType<PageThumbnail>(list.SelectedItem).Identity);
                Assert.True(session.Views.TryGet(1, out var saved));
                Assert.Equal(1.25, saved.Scale);

                var tree = Assert.IsType<TreeView>(window.FindName("BookmarkTree"));
                Assert.Equal(2, tree.Items.Count);
                Assert.Equal(2, session.Bookmarks[0].Page);
                Assert.Equal(4, session.Bookmarks[1].Page);
                var imported = Assert.IsType<TreeViewItem>(tree.Items[0]);
                imported.IsSelected = true;
                Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                Assert.Equal(4, Assert.IsType<PageThumbnail>(list.SelectedItem).Identity);
            }, bookmarkPage: 1);
        }
        finally
        {
            if (File.Exists(extra))
            {
                File.Delete(extra);
            }
        }
    }

    [Fact]
    public void Escape_drop_outside_and_invalid_files_leave_pages_unchanged()
    {
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Four", 72, 520, "Helvetica", 12))
                .Save(extra);
            RunHost(3, (window, list, session, pages) =>
            {
                var drop = InsertPoint(list, 0);
                pages.FileOver(drop, [extra]);
                Assert.True(pages.Dragging);
                RaiseEscape(window);
                Assert.False(pages.Dragging);
                Assert.Equal(3, session.PageCount);
                Assert.Equal(new[] { 1, 2, 3 }, Identities(session));

                pages.FileOver(drop, [extra]);
                ViewerTestHost.Await(pages.FileDrop(new Point(-20, -20), [extra], inside: false));
                Assert.Equal(3, session.PageCount);

                pages.FileOver(drop, [extra, extra]);
                Assert.False(pages.Dragging);
                ViewerTestHost.Await(pages.FileDrop(drop, [extra, extra], inside: true));
                Assert.Equal(3, session.PageCount);

                var text = Path.ChangeExtension(extra, ".txt");
                pages.FileOver(drop, [text]);
                Assert.False(pages.Dragging);
                ViewerTestHost.Await(pages.FileDrop(drop, [text], inside: true));
                Assert.Equal(new[] { 1, 2, 3 }, Identities(session));
                Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
            });
        }
        finally
        {
            if (File.Exists(extra))
            {
                File.Delete(extra);
            }
        }
    }

    [Fact]
    public void Multi_column_file_drop_uses_one_linear_insertion_index()
    {
        var extra = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Five", 72, 520, "Helvetica", 12))
                .Save(extra);
            RunHost(4, (window, list, session, pages) =>
            {
                var pane = Assert.IsType<ColumnDefinition>(window.FindName("PaneColumn"));
                var thumbWidth = Assert.IsType<double>(window.FindResource("App.ThumbWidth"));
                var gap = Assert.IsType<double>(window.FindResource("App.ThumbGap"));
                WidenUntil(window, pane, list, 2, thumbWidth, gap);
                var wrap = FindWrap(list);
                Assert.Equal(2, wrap.ReadLayout().Columns);

                var drop = InsertPoint(list, 1);
                pages.FileOver(drop, [extra]);
                Assert.Equal(1, pages.InsertionIndex);
                ViewerTestHost.Await(pages.FileDrop(drop, [extra], inside: true));
                Assert.Equal(new[] { 1, 5, 2, 3, 4 }, Identities(session));
                Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Identity);
                Assert.Equal(5, Assert.IsType<PageThumbnail>(list.Items[1]).Identity);
            });
        }
        finally
        {
            if (File.Exists(extra))
            {
                File.Delete(extra);
            }
        }
    }

    private static void RunHost(
        int pageCount,
        Action<SurfaceHostWindow, ListBox, DocumentSession, PagesPanel> body,
        int? bookmarkPage = null)
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= pageCount; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            if (bookmarkPage is int pageIndex)
            {
                builder.AddBookmark("Notes", pageIndex);
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 20000);
                    opening.GetAwaiter().GetResult();
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem, 10000);
                    list.UpdateLayout();
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var pages = Assert.IsType<PagesPanel>(window.Pages);
                    body(window, list, session, pages);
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
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static Point SlotCenter(ListBox list, int index)
    {
        var wrap = FindWrap(list);
        var slot = ThumbnailInsert.Slot(wrap.ReadLayout(), index);
        return wrap.TranslatePoint(new Point(slot.X + (slot.Width / 2), slot.Y + (slot.Height / 2)), list);
    }

    private static Point InsertPoint(ListBox list, int insertionIndex)
    {
        var wrap = FindWrap(list);
        var layout = wrap.ReadLayout();
        if (insertionIndex <= 0)
        {
            var slot = ThumbnailInsert.Slot(layout, 0);
            return wrap.TranslatePoint(new Point(slot.X + 2, slot.Y + (slot.Height / 2)), list);
        }

        var target = ThumbnailInsert.Slot(layout, insertionIndex);
        return wrap.TranslatePoint(new Point(target.X + 2, target.Y + (target.Height / 2)), list);
    }

    private static Point DragPoint(Point start)
    {
        return new Point(
            start.X + SystemParameters.MinimumHorizontalDragDistance + 1,
            start.Y + SystemParameters.MinimumVerticalDragDistance + 1);
    }

    private static void WidenUntil(
        SurfaceHostWindow window,
        ColumnDefinition pane,
        ListBox list,
        int columns,
        double thumbWidth,
        double gap)
    {
        var needed = (columns * thumbWidth) + ((columns - 1) * gap);
        var limit = window.ActualWidth - thumbWidth;
        while (list.ActualWidth < needed && pane.ActualWidth < limit)
        {
            pane.Width = new GridLength(pane.ActualWidth + thumbWidth);
            window.UpdateLayout();
        }

        ViewerTestHost.Until(() => FindWrap(list).ReadLayout().Columns >= columns, 5000);
        list.UpdateLayout();
    }

    private static ThumbnailWrapPanel FindWrap(DependencyObject root)
    {
        var found = FindWrapOrNull(root);
        Assert.NotNull(found);
        return found;
    }

    private static ThumbnailWrapPanel? FindWrapOrNull(DependencyObject root)
    {
        if (root is ThumbnailWrapPanel wrap)
        {
            return wrap;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindWrapOrNull(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static PageThumbnail FindThumb(ListBox list, int identity)
    {
        for (var index = 0; index < list.Items.Count; index++)
        {
            var thumb = Assert.IsType<PageThumbnail>(list.Items[index]);
            if (thumb.Identity == identity)
            {
                return thumb;
            }
        }

        throw new InvalidOperationException("The thumbnail identity is missing.");
    }

    private static bool HasImages(ListBox list, int count)
    {
        if (list.Items.Count < count)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (!Assert.IsType<PageThumbnail>(list.Items[index]).HasImage)
            {
                return false;
            }
        }

        return true;
    }

    private static int[] Identities(DocumentSession session)
    {
        var identities = new int[session.PageCount];
        for (var index = 0; index < session.PageCount; index++)
        {
            identities[index] = session.IdentityAt(index);
        }

        return identities;
    }

    private static double ThemeOpacity(SurfaceHostWindow window, string key)
    {
        return Assert.IsType<double>(window.FindResource(key));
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

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }
}
