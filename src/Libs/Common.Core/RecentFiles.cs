using System.Text.Json;

namespace Common.Core;

/// <summary>
/// Last opened document paths in the UI settings store.
/// The store is the source of truth; this type does not keep a list of its own.
/// </summary>
public static class RecentFiles
{
    public const string Key = "RecentFiles";
    private const int Limit = 10;

    public static async Task<IReadOnlyList<string>> LoadAsync(
        UIPersistence store,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stored = await store.LoadAsync(Key, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        try
        {
            var paths = JsonSerializer.Deserialize<string[]>(stored);
            if (paths is null || paths.Length == 0)
            {
                return [];
            }

            var kept = new List<string>(paths.Length);
            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path) || Contains(kept, path))
                {
                    continue;
                }

                kept.Add(path);
                if (kept.Count == Limit)
                {
                    break;
                }
            }

            return kept;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static async Task RecordAsync(
        UIPersistence store,
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var current = await LoadAsync(store, cancellationToken).ConfigureAwait(false);
        var next = new List<string>(Math.Min(Limit, current.Count + 1)) { path };
        foreach (var existing in current)
        {
            if (string.Equals(existing, path, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            next.Add(existing);
            if (next.Count == Limit)
            {
                break;
            }
        }

        await store.SaveAsync(Key, JsonSerializer.Serialize(next), cancellationToken).ConfigureAwait(false);
    }

    private static bool Contains(List<string> paths, string path)
    {
        foreach (var existing in paths)
        {
            if (string.Equals(existing, path, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
