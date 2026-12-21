using System.Text.Json;
using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class UIPersistenceTests
{
    [Fact]
    public void Constructor_rejects_null_or_empty_path()
    {
        Assert.Throws<ArgumentNullException>(() => new UIPersistence(null!));
        Assert.Throws<ArgumentException>(() => new UIPersistence(string.Empty));
    }

    [Fact]
    public async Task Load_missing_file_returns_empty()
    {
        var store = new UIPersistence(NewPath());
        Assert.Equal(string.Empty, await store.LoadAsync("Note"));
    }

    [Fact]
    public async Task Load_empty_file_returns_empty()
    {
        var path = NewPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, string.Empty);
            var store = new UIPersistence(path);
            Assert.Equal(string.Empty, await store.LoadAsync("Note"));
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Save_then_load_round_trips_and_keeps_other_keys()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await store.SaveAsync("Note", "alpha");
            await store.SaveAsync("Other", "beta");
            Assert.Equal("alpha", await store.LoadAsync("Note"));
            Assert.Equal("beta", await store.LoadAsync("Other"));
            Assert.Equal(string.Empty, await store.LoadAsync("Missing"));
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Load_invalid_json_throws()
    {
        var path = NewPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, "{");
            var store = new UIPersistence(path);
            await Assert.ThrowsAsync<JsonException>(() => store.LoadAsync("Note"));
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Save_waits_until_a_reader_releases_the_file()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await store.SaveAsync("Note", "alpha");
            await using var hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var save = store.SaveAsync("Note", "beta");
            await Task.Delay(80);
            Assert.False(save.IsCompleted);
            await hold.DisposeAsync();
            await save;
            Assert.Equal("beta", await store.LoadAsync("Note"));
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Save_and_load_reject_null_arguments()
    {
        var store = new UIPersistence(NewPath());
        await Assert.ThrowsAsync<ArgumentNullException>(() => store.SaveAsync(null!, "alpha"));
        await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(string.Empty, "alpha"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => store.SaveAsync("Note", null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => store.LoadAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => store.LoadAsync(string.Empty));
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
