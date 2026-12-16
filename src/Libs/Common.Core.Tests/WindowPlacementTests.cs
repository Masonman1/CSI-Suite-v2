using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class WindowPlacementTests
{
    [Fact]
    public async Task Save_then_load_round_trips_bounds_and_state()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var saved = new WindowPlacement();
            await saved.SaveAsync(store, -20, 10.5, 800, 600, "Maximized");

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(-20, loaded.Left);
            Assert.Equal(10.5, loaded.Top);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
            Assert.Equal("Maximized", loaded.State);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Missing_store_keeps_the_default_size_and_no_position()
    {
        var placement = new WindowPlacement();
        await placement.LoadAsync(new UIPersistence(NewPath()));
        Assert.False(placement.HasPosition);
        Assert.Equal(WindowSize.Width, placement.Width);
        Assert.Equal(WindowSize.Height, placement.Height);
        Assert.Equal(string.Empty, placement.State);
    }

    [Fact]
    public async Task Invalid_size_is_ignored_and_a_stored_position_is_kept()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await store.SaveAsync("Width", "nope");
            await store.SaveAsync("Height", "0");
            await store.SaveAsync("Left", "12");
            await store.SaveAsync("Top", "24");

            var placement = new WindowPlacement();
            await placement.LoadAsync(store);
            Assert.True(placement.HasPosition);
            Assert.Equal(12, placement.Left);
            Assert.Equal(24, placement.Top);
            Assert.Equal(WindowSize.Width, placement.Width);
            Assert.Equal(WindowSize.Height, placement.Height);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Save_rejects_a_missing_store_and_a_non_positive_size()
    {
        var placement = new WindowPlacement();
        await Assert.ThrowsAsync<ArgumentNullException>(() => placement.SaveAsync(null!, 0, 0, 800, 600, "Normal"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            placement.SaveAsync(new UIPersistence(NewPath()), 0, 0, 0, 600, "Normal"));
    }

    [Fact]
    public async Task Save_rejects_a_non_finite_position()
    {
        var placement = new WindowPlacement();
        var store = new UIPersistence(NewPath());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            placement.SaveAsync(store, double.NaN, 0, 800, 600, "Normal"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            placement.SaveAsync(store, 0, double.PositiveInfinity, 800, 600, "Normal"));
    }

    private static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-ui-" + Guid.NewGuid().ToString("N"), "ui.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
