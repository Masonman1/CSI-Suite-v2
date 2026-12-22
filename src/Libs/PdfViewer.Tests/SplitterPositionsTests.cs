using System.IO;
using Common.Core;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class SplitterPositionsTests
{
    [Fact]
    public async Task Save_then_load_round_trips_pane_width_and_split_ratio()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var saved = new SplitterPositions();
            await saved.SaveAsync(store, 220, 0.35);

            var loaded = new SplitterPositions();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPaneWidth);
            Assert.Equal(220, loaded.PaneWidth);
            Assert.Equal(0.35, loaded.SplitRatio);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Missing_store_keeps_the_default_ratio_and_no_pane_width()
    {
        var positions = new SplitterPositions();
        await positions.LoadAsync(new UIPersistence(NewPath()));
        Assert.False(positions.HasPaneWidth);
        Assert.Equal(0.5, positions.SplitRatio);
    }

    [Fact]
    public async Task Invalid_values_are_ignored()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await store.SaveAsync("PaneWidth", "nope");
            await store.SaveAsync("SplitRatio", "1.5");

            var positions = new SplitterPositions();
            await positions.LoadAsync(store);
            Assert.False(positions.HasPaneWidth);
            Assert.Equal(0.5, positions.SplitRatio);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Save_rejects_a_missing_store_and_an_invalid_size()
    {
        var positions = new SplitterPositions();
        await Assert.ThrowsAsync<ArgumentNullException>(() => positions.SaveAsync(null!, 168, 0.5));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            positions.SaveAsync(new UIPersistence(NewPath()), 0, 0.5));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            positions.SaveAsync(new UIPersistence(NewPath()), 168, 1));
    }

    private static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-split-" + Guid.NewGuid().ToString("N"), "ui.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
