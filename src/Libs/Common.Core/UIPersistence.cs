using System.Text.Json;

namespace Common.Core;

public sealed class UIPersistence
{
    private readonly string _filePath;

    public UIPersistence(string filePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        _filePath = filePath;
    }

    public async Task SaveAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(value);

        var map = await ReadAsync(cancellationToken).ConfigureAwait(false);
        map[key] = value;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, map, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> LoadAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        var map = await ReadAsync(cancellationToken).ConfigureAwait(false);
        return map.TryGetValue(key, out var stored) ? stored ?? string.Empty : string.Empty;
    }

    private async Task<Dictionary<string, string>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(_filePath);
        if (stream.Length == 0)
        {
            return [];
        }

        var map = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return map ?? [];
    }
}
