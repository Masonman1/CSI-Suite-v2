using System.Text.Json;

namespace Common.Core;

/// <summary>
/// Reads and writes the UI settings file.
/// LoadAsync and SaveAsync retry IOException while another reader or writer holds the file,
/// then rethrow if the file stays locked. UIPersistence is the single owner of that retry.
/// A successful first attempt is unchanged for every caller.
/// </summary>
public sealed class UIPersistence
{
    private const int Attempts = 12;
    private const int PauseMilliseconds = 25;
    private readonly string _filePath;

    public UIPersistence(string filePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        _filePath = filePath;
    }

    public Task SaveAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(value);
        return RetryAsync(() => SaveOnceAsync(key, value, cancellationToken), cancellationToken);
    }

    public Task<string> LoadAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return RetryAsync(() => LoadOnceAsync(key, cancellationToken), cancellationToken);
    }

    private async Task SaveOnceAsync(string key, string value, CancellationToken cancellationToken)
    {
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

    private async Task<string> LoadOnceAsync(string key, CancellationToken cancellationToken)
    {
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

    private static async Task RetryAsync(Func<Task> work, CancellationToken cancellationToken)
    {
        await RetryAsync(async () =>
        {
            await work().ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<T> RetryAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await work().ConfigureAwait(false);
            }
            catch (IOException)
            {
                if (attempt >= Attempts)
                {
                    throw;
                }

                await Task.Delay(PauseMilliseconds, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
