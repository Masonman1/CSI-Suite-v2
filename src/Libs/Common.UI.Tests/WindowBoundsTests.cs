using System.IO;
using Common.Core;
using Common.UI;
using Xunit;

namespace Common.UI.Tests;

public sealed class WindowBoundsTests
{
    [Fact]
    public async Task Finite_normal_bounds_round_trip()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var stored = new WindowPlacement();
            var finite = WindowBounds.Finite(-20, 10.5, 800, 600, stored);
            await stored.SaveAsync(store, finite.Left, finite.Top, finite.Width, finite.Height, "Normal");

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(-20, loaded.Left);
            Assert.Equal(10.5, loaded.Top);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
            Assert.Equal("Normal", loaded.State);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Non_finite_position_keeps_the_stored_position()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var stored = new WindowPlacement();
            await stored.SaveAsync(store, 12, 24, 800, 600, "Normal");
            await stored.LoadAsync(store);
            var finite = WindowBounds.Finite(30, double.NaN, 700, 500, stored);
            await stored.SaveAsync(store, finite.Left, finite.Top, finite.Width, finite.Height, "Normal");

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(12, loaded.Left);
            Assert.Equal(24, loaded.Top);
            Assert.Equal(700, loaded.Width);
            Assert.Equal(500, loaded.Height);
            Assert.Equal("Normal", loaded.State);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Non_finite_size_keeps_the_stored_size()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var stored = new WindowPlacement();
            await stored.SaveAsync(store, 12, 24, 800, 600, "Normal");
            await stored.LoadAsync(store);
            var finite = WindowBounds.Finite(double.PositiveInfinity, double.NegativeInfinity, double.NaN, 0, stored);
            await stored.SaveAsync(store, finite.Left, finite.Top, finite.Width, finite.Height, "Maximized");

            var loaded = new WindowPlacement();
            await loaded.LoadAsync(store);
            Assert.True(loaded.HasPosition);
            Assert.Equal(12, loaded.Left);
            Assert.Equal(24, loaded.Top);
            Assert.Equal(800, loaded.Width);
            Assert.Equal(600, loaded.Height);
            Assert.Equal("Maximized", loaded.State);
        }
        finally
        {
            Delete(path);
        }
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
