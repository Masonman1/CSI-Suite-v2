using System.IO;
using System.Windows;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class DocumentViewPersistenceTests
{
    [Fact]
    public async Task Save_and_load_round_trip_page_zoom_center_and_per_page_views()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new UIPersistence(path);
            var views = new DocumentViewPersistence(store, DocumentViewPersistence.Primary);
            var written = new DocumentViewState();
            written.Write(new PageViewState(1, 1.5, new Point(10, 20)));
            written.Write(new PageViewState(2, 2.25, new Point(30, 40)));
            written.SetPosition(Position.Continuous(2, 1.75, 16, 28));
            await views.SaveAsync("doc.pdf", written);

            var loaded = new DocumentViewState();
            await views.LoadAsync("doc.pdf", loaded);
            Assert.Equal(2, loaded.Page);
            Assert.Equal(1.75, loaded.Zoom);
            Assert.Equal(DocumentViewMode.Continuous, loaded.Mode);
            Assert.Equal(2, loaded.Position.AnchorPage);
            Assert.Equal(16, loaded.Position.OffsetWithinPage);
            Assert.Equal(28, loaded.Position.HorizontalOffset);
            Assert.Equal(Position.Continuous(2, 1.75, 16, 28), loaded.Position);
            Assert.True(loaded.TryGet(1, out var first));
            Assert.Equal(new PageViewState(1, 1.5, new Point(10, 20)), first);
            Assert.True(loaded.TryGet(2, out var second));
            Assert.Equal(new PageViewState(2, 2.25, new Point(30, 40)), second);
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
    public async Task Load_missing_key_leaves_the_default_view()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new UIPersistence(path);
            var views = new DocumentViewPersistence(store, DocumentViewPersistence.Primary);
            var loaded = new DocumentViewState();
            loaded.Write(new PageViewState(1, 1.5, new Point(10, 20)));
            await views.LoadAsync("missing.pdf", loaded);
            Assert.Equal(0, loaded.Page);
            Assert.False(loaded.TryGet(1, out _));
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
    public async Task Keys_keep_pane_and_session_views_apart()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new UIPersistence(path);
            var primaryViews = new DocumentViewPersistence(store, DocumentViewPersistence.Primary);
            var secondViews = new DocumentViewPersistence(store, DocumentViewPersistence.Second);
            var primary = new DocumentViewState();
            primary.Write(new PageViewState(1, 1.1, new Point(4, 5)));
            primary.SetPosition(Position.SinglePage(1, 1.1, new Point(4, 5), 0));
            var second = new DocumentViewState();
            second.Write(new PageViewState(2, 2.2, new Point(6, 7)));
            second.SetPosition(Position.SinglePage(2, 2.2, new Point(6, 7), 0));
            await primaryViews.SaveAsync("a.pdf", primary);
            await secondViews.SaveAsync("a.pdf", second);
            await primaryViews.SaveAsync("b.pdf", second);

            var loadedPrimary = new DocumentViewState();
            await primaryViews.LoadAsync("a.pdf", loadedPrimary);
            Assert.Equal(1, loadedPrimary.Page);
            Assert.Equal(1.1, loadedPrimary.Zoom);

            var loadedSecond = new DocumentViewState();
            await secondViews.LoadAsync("a.pdf", loadedSecond);
            Assert.Equal(2, loadedSecond.Page);
            Assert.Equal(2.2, loadedSecond.Zoom);

            var loadedOther = new DocumentViewState();
            await primaryViews.LoadAsync("b.pdf", loadedOther);
            Assert.Equal(2, loadedOther.Page);
            Assert.Equal(2.2, loadedOther.Zoom);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
