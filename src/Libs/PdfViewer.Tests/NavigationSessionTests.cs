using System.IO;
using System.Windows.Controls;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class NavigationSessionTests
{
    [Fact]
    public void Switching_tabs_and_closing_another_tab_keeps_the_open_document_navigation()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-nav-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            Write(firstPath, "Alpha", 3, "Alpha mark");
            Write(secondPath, "Beta", 2, "Beta mark");
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(storePath, firstPath);
                try
                {
                    var first = Assert.IsType<DocumentSession>(window.Session);
                    var firstList = window.CurrentPageList;
                    ViewerTestHost.Until(() => firstList.Items.Count == 3 && firstList.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
                    window.UpdateLayout();
                    var firstThumb = Assert.IsType<PageThumbnail>(firstList.Items[0]);
                    var firstContainer = Assert.IsType<ListBoxItem>(firstList.ItemContainerGenerator.ContainerFromIndex(0));
                    var firstBookmark = Assert.IsType<TreeViewItem>(Assert.Single(window.CurrentBookmarkTree.Items));
                    Assert.Equal("Alpha mark", firstBookmark.Header?.ToString());
                    ViewerTestHost.Until(() => firstThumb.HasImage, 10000);
                    var firstImage = firstThumb.Image;
                    Assert.NotNull(firstImage);

                    Open(window, secondPath);
                    var second = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(first, second);
                    var strip = DocumentPaneTabs.HostStrip(window);
                    Assert.Equal(2, strip.Items.Count);

                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, first));
                    window.UpdateLayout();
                    AssertKept(window, first, firstThumb, firstContainer, firstBookmark, firstImage);

                    DocumentPaneTabs.SelectTab(strip, 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, second));
                    DocumentPaneTabs.SelectTab(strip, 0);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, first));
                    window.UpdateLayout();
                    AssertKept(window, first, firstThumb, firstContainer, firstBookmark, firstImage);

                    DocumentPaneTabs.CloseTab(strip, 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, first) && strip.Items.Count == 1);
                    window.UpdateLayout();
                    AssertKept(window, first, firstThumb, firstContainer, firstBookmark, firstImage);
                    Assert.False(window.HasNavigation(second));
                    Assert.True(window.HasNavigation(first));

                    DocumentPaneTabs.CloseTab(strip, 0);
                    ViewerTestHost.Until(() => window.Session is null && strip.Items.Count == 0);
                    Assert.False(window.HasNavigation(first));
                    Assert.Empty(window.CurrentPageList.Items);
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
    public void Closing_the_showing_tab_keeps_the_remaining_document_navigation()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var secondPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-nav-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            Write(firstPath, "Keep", 2, "Keep mark");
            Write(secondPath, "Drop", 2, "Drop mark");
            ViewerTestHost.Run(() =>
            {
                var window = OpenHost(storePath, firstPath);
                try
                {
                    var first = Assert.IsType<DocumentSession>(window.Session);
                    var firstList = window.CurrentPageList;
                    ViewerTestHost.Until(() => firstList.Items.Count == 2 && firstList.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
                    window.UpdateLayout();
                    var firstThumb = Assert.IsType<PageThumbnail>(firstList.Items[0]);
                    var firstContainer = Assert.IsType<ListBoxItem>(firstList.ItemContainerGenerator.ContainerFromIndex(0));
                    var firstBookmark = Assert.IsType<TreeViewItem>(Assert.Single(window.CurrentBookmarkTree.Items));

                    Open(window, secondPath);
                    var second = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(first, second);
                    var strip = DocumentPaneTabs.HostStrip(window);
                    DocumentPaneTabs.CloseTab(strip, 1);
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, first) && strip.Items.Count == 1);
                    window.UpdateLayout();
                    Assert.Same(firstThumb, Assert.IsType<PageThumbnail>(window.CurrentPageList.Items[0]));
                    Assert.Same(firstContainer, window.CurrentPageList.ItemContainerGenerator.ContainerFromIndex(0));
                    Assert.Same(firstBookmark, Assert.Single(window.CurrentBookmarkTree.Items));
                    Assert.False(window.HasNavigation(second));
                    Assert.True(window.HasNavigation(first));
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

    private static void AssertKept(
        SurfaceHostWindow window,
        DocumentSession session,
        PageThumbnail thumb,
        ListBoxItem container,
        TreeViewItem bookmark,
        object? image)
    {
        Assert.Same(session, window.Session);
        Assert.Same(thumb, Assert.IsType<PageThumbnail>(window.CurrentPageList.Items[0]));
        Assert.Same(container, window.CurrentPageList.ItemContainerGenerator.ContainerFromIndex(0));
        Assert.Same(bookmark, Assert.Single(window.CurrentBookmarkTree.Items));
        Assert.Same(image, thumb.Image);
        Assert.True(thumb.HasImage);
        Assert.True(window.HasNavigation(session));
    }

    private static SurfaceHostWindow OpenHost(string storePath, string path)
    {
        var window = DocumentPaneTabs.OpenHost(storePath);
        Open(window, path);
        return window;
    }

    private static void Open(SurfaceHostWindow window, string path)
    {
        ViewerTestHost.Await(window.OpenDocumentAsync(path));
        ViewerTestHost.Until(() => window.Session is DocumentSession session && session.PageCount > 0, 10000);
    }

    private static void Write(string path, string text, int pages, string bookmark)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(item => item.AddText(text, 72, 520, "Helvetica", 12));
        }

        builder.AddBookmark(bookmark, 1);
        builder.Save(path);
    }

    private static void Delete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
