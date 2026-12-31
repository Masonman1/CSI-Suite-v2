using System.Text.Json;
using Common.Core;
using Xunit;

namespace Common.Core.Tests;

public sealed class RecentFilesTests
{
    [Fact]
    public async Task Record_puts_the_newest_path_first_and_round_trips_through_the_store()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await RecentFiles.RecordAsync(store, @"C:\docs\one.pdf");
            await RecentFiles.RecordAsync(store, @"C:\docs\two.pdf");

            var loaded = await RecentFiles.LoadAsync(store);
            Assert.Equal(new[] { @"C:\docs\two.pdf", @"C:\docs\one.pdf" }, loaded);

            var again = new UIPersistence(path);
            Assert.Equal(loaded, await RecentFiles.LoadAsync(again));
            Assert.Equal("RecentFiles", RecentFiles.Key);
            var json = await File.ReadAllTextAsync(path);
            using var document = JsonDocument.Parse(json);
            Assert.True(document.RootElement.TryGetProperty(RecentFiles.Key, out var stored));
            Assert.Equal(JsonValueKind.String, stored.ValueKind);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Record_moves_a_duplicate_path_to_the_front()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await RecentFiles.RecordAsync(store, @"C:\docs\one.pdf");
            await RecentFiles.RecordAsync(store, @"C:\docs\two.pdf");
            await RecentFiles.RecordAsync(store, @"C:\docs\ONE.pdf");

            var loaded = await RecentFiles.LoadAsync(store);
            Assert.Equal(new[] { @"C:\docs\ONE.pdf", @"C:\docs\two.pdf" }, loaded);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Record_caps_the_list_at_ten_most_recent_paths()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            for (var index = 1; index <= 12; index++)
            {
                await RecentFiles.RecordAsync(store, @"C:\docs\" + index + ".pdf");
            }

            var loaded = await RecentFiles.LoadAsync(store);
            Assert.Equal(10, loaded.Count);
            Assert.Equal(@"C:\docs\12.pdf", loaded[0]);
            Assert.Equal(@"C:\docs\3.pdf", loaded[9]);
            Assert.DoesNotContain(@"C:\docs\1.pdf", loaded);
            Assert.DoesNotContain(@"C:\docs\2.pdf", loaded);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Missing_or_invalid_store_value_loads_an_empty_list()
    {
        var missing = await RecentFiles.LoadAsync(new UIPersistence(NewPath()));
        Assert.Empty(missing);

        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            await store.SaveAsync(RecentFiles.Key, "{");
            Assert.Empty(await RecentFiles.LoadAsync(store));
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
