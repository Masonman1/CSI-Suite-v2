using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PdfLibrary.Builder;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class ThumbnailDragVisualTests
{
    [Fact]
    public void Drag_shows_the_ghost_and_insert_bar_on_the_current_list_and_drop_reorders()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-drag-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            Write(firstPath, "One", 3);
            Write(secondPath, "Two", 3);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(firstPath));
                    var firstList = ReadyList(window);
                    var pages = Assert.IsType<PagesPanel>(window.Pages);
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);

                    var start = SlotCenter(firstList, 2);
                    pages.PointerDown(2, start);
                    pages.PointerMove(DragPoint(start));
                    firstList.UpdateLayout();
                    AssertDragVisuals(pages, firstList);

                    var drop = InsertPoint(firstList, 0);
                    pages.PointerMove(drop);
                    firstList.UpdateLayout();
                    AssertDragVisuals(pages, firstList);
                    pages.PointerUp(drop, inside: true);
                    window.UpdateLayout();
                    Assert.Equal(new[] { 3, 1, 2 }, Identities(firstSession));
                    AssertDragVisualsGone(pages, firstList);

                    ViewerTestHost.Await(window.OpenDocumentAsync(secondPath));
                    var secondList = ReadyList(window);
                    Assert.NotSame(firstList, secondList);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    var secondStart = SlotCenter(secondList, 2);
                    pages.PointerDown(2, secondStart);
                    pages.PointerMove(DragPoint(secondStart));
                    secondList.UpdateLayout();
                    AssertDragVisuals(pages, secondList);
                    pages.Cancel();
                    secondList.UpdateLayout();
                    Assert.Equal(new[] { 1, 2, 3 }, Identities(secondSession));
                    AssertDragVisualsGone(pages, secondList);

                    var strip = DocumentPaneTabs.HostStrip(window);
                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession));
                    window.UpdateLayout();
                    var restored = ReadyList(window);
                    Assert.Same(firstList, restored);
                    var restoredStart = SlotCenter(restored, 2);
                    pages.PointerDown(2, restoredStart);
                    pages.PointerMove(DragPoint(restoredStart));
                    restored.UpdateLayout();
                    AssertDragVisuals(pages, restored);
                    pages.Cancel();
                    restored.UpdateLayout();
                    AssertDragVisualsGone(pages, restored);
                    Assert.Equal(new[] { 3, 1, 2 }, Identities(firstSession));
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
            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Drag_on_the_second_document_shows_a_ghost_image()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-drag-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            Write(firstPath, "One", 3);
            Write(secondPath, "Two", 3);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(firstPath));
                    ReadyList(window);
                    ViewerTestHost.Await(window.OpenDocumentAsync(secondPath));
                    var secondList = ReadyList(window);
                    var pages = Assert.IsType<PagesPanel>(window.Pages);
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    var secondStart = SlotCenter(secondList, 2);
                    pages.PointerDown(2, secondStart);
                    pages.PointerMove(DragPoint(secondStart));
                    secondList.UpdateLayout();
                    AssertDragVisuals(pages, secondList);
                    pages.Cancel();
                    secondList.UpdateLayout();
                    Assert.Equal(new[] { 1, 2, 3 }, Identities(secondSession));
                    AssertDragVisualsGone(pages, secondList);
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
            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Drag_after_the_move_page_dialog_shows_a_ghost_image()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-drag-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            WriteBookmarks(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ShowBookmarks(window);
                    MovePage(window, "One", after: true, "4");
                    ShowPagesTab(window);
                    var list = ReadyList(window);
                    var pages = Assert.IsType<PagesPanel>(window.Pages);
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    Assert.Equal(new[] { 2, 3, 4, 1 }, Identities(session));

                    var start = SlotCenter(list, 2);
                    pages.PointerDown(2, start);
                    pages.PointerMove(DragPoint(start));
                    list.UpdateLayout();
                    AssertDragVisuals(pages, list);
                    pages.Cancel();
                    list.UpdateLayout();
                    AssertDragVisualsGone(pages, list);
                    Assert.Equal(new[] { 2, 3, 4, 1 }, Identities(session));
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
            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Drag_after_a_reordered_save_shows_a_ghost_image()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-thumb-drag-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            Write(path, "One", 3);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    var list = ReadyList(window);
                    var pages = Assert.IsType<PagesPanel>(window.Pages);
                    var session = Assert.IsType<DocumentSession>(window.Session);

                    var start = SlotCenter(list, 2);
                    pages.PointerDown(2, start);
                    var drop = InsertPoint(list, 0);
                    pages.PointerMove(drop);
                    pages.PointerUp(drop, inside: true);
                    window.UpdateLayout();
                    Assert.Equal(new[] { 3, 1, 2 }, Identities(session));
                    Assert.True(session.IsDirty);

                    Assert.IsType<MenuItem>(window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    window.UpdateLayout();
                    ViewerTestHost.Until(() => !session.IsDirty, 10000);
                    Assert.False(session.IsDirty);
                    Assert.Equal(new[] { 1, 2, 3 }, Identities(session));

                    list = ReadyList(window);
                    start = SlotCenter(list, 2);
                    pages.PointerDown(2, start);
                    pages.PointerMove(DragPoint(start));
                    list.UpdateLayout();
                    AssertDragVisuals(pages, list);
                    pages.Cancel();
                    list.UpdateLayout();
                    AssertDragVisualsGone(pages, list);
                    Assert.Equal(new[] { 1, 2, 3 }, Identities(session));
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
            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static ListBox ReadyList(SurfaceHostWindow window)
    {
        var list = window.CurrentPageList;
        ViewerTestHost.Until(() => list.Items.Count > 0 && list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem, 10000);
        list.UpdateLayout();
        window.UpdateLayout();
        return list;
    }

    private static void AssertDragVisuals(PagesPanel pages, ListBox list)
    {
        Assert.True(pages.Dragging);
        Assert.True(pages.Ghost.IsOpen);
        var ghost = Assert.IsAssignableFrom<FrameworkElement>(pages.Ghost.Child);
        Assert.True(ghost.IsVisible);
        Assert.True(ghost.ActualWidth > 0);
        Assert.True(ghost.ActualHeight > 0);
        Assert.True(ghost.RenderSize.Width > 0);
        Assert.True(ghost.RenderSize.Height > 0);
        var image = Assert.IsType<Image>(Assert.IsType<Border>(pages.Ghost.Child).Child);
        var source = Assert.IsAssignableFrom<BitmapSource>(image.Source);
        Assert.True(source.PixelWidth > 0);
        Assert.True(source.PixelHeight > 0);
        Assert.True(OpaquePixels(source) > 0);

        var bar = Assert.IsType<ThumbnailInsertBar>(pages.Bar);
        Assert.Same(list, bar.AdornedElement);
        Assert.True(bar.IsVisible);
        Assert.True(bar.ActualWidth > 0);
        Assert.True(bar.ActualHeight > 0);
        Assert.True(bar.RenderSize.Width > 0);
        Assert.True(bar.RenderSize.Height > 0);
        var layer = AdornerLayer.GetAdornerLayer(list);
        Assert.NotNull(layer);
        var adorners = layer.GetAdorners(list);
        Assert.NotNull(adorners);
        Assert.Contains(bar, adorners);
        Assert.NotNull(PresentationSource.FromDependencyObject(bar));
        Assert.NotNull(PresentationSource.FromDependencyObject(ghost));
    }

    private static void AssertDragVisualsGone(PagesPanel pages, ListBox list)
    {
        Assert.False(pages.Dragging);
        Assert.False(pages.Ghost.IsOpen);
        Assert.Null(pages.Bar);
        var layer = AdornerLayer.GetAdornerLayer(list);
        var adorners = layer?.GetAdorners(list);
        Assert.True(adorners is null || adorners.Length == 0);
    }

    private static int OpaquePixels(BitmapSource source)
    {
        BitmapSource pixelsSource = source.Format == PixelFormats.Pbgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        var stride = pixelsSource.PixelWidth * 4;
        var pixels = new byte[stride * pixelsSource.PixelHeight];
        pixelsSource.CopyPixels(pixels, stride, 0);
        var opaque = 0;
        for (var index = 3; index < pixels.Length; index += 4)
        {
            if (pixels[index] > 8)
            {
                opaque++;
            }
        }

        return opaque;
    }

    private static void Write(string path, string label, int pages)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 1; page <= pages; page++)
        {
            builder.AddPage(content => content.AddText(label + page, 72, 520, "Helvetica", 12));
        }

        builder.Save(path);
    }

    private static void WriteBookmarks(string path)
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

    private static void ShowBookmarks(SurfaceHostWindow window)
    {
        var tabs = Assert.IsType<TabControl>(Assert.IsType<Border>(window.FindName("SidePane")).Child);
        Assert.IsType<TabItem>(tabs.Items[1]).IsSelected = true;
        window.UpdateLayout();
    }

    private static void ShowPagesTab(SurfaceHostWindow window)
    {
        var tabs = Assert.IsType<TabControl>(Assert.IsType<Border>(window.FindName("SidePane")).Child);
        Assert.IsType<TabItem>(tabs.Items[0]).IsSelected = true;
        window.UpdateLayout();
    }

    private static void MovePage(SurfaceHostWindow window, string title, bool after, string target)
    {
        window.Dispatcher.BeginInvoke(() => AcceptMove(window, after, target));
        var item = FindBookmark(window.CurrentBookmarkTree, title);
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
        MovePageDialog? dialog = null;
        ViewerTestHost.Until(() => (dialog = FindDialog(owner)) is not null, 10000);
        if (after)
        {
            dialog!.AfterChoice.IsChecked = true;
        }
        else
        {
            dialog!.BeforeChoice.IsChecked = true;
        }

        dialog.PageText.Text = target;
        dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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

    private static TreeViewItem FindBookmark(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (Equals(Assert.IsType<BookmarkHeader>(item.Header).Title, title))
            {
                return item;
            }
        }

        throw new InvalidOperationException("The bookmark tree has no " + title + " item.");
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

    private static void Delete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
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
}
