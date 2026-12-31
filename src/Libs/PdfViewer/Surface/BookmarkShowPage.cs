using Common.Core;

namespace PdfViewer.Surface;

internal static class BookmarkShowPage
{
    public const string Key = "BookmarkShowPage";

    public static async Task<bool> LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stored = await store.LoadAsync(Key, cancellationToken).ConfigureAwait(false);
        return string.Equals(stored, "true", StringComparison.OrdinalIgnoreCase);
    }

    public static Task SaveAsync(UIPersistence store, bool show, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.SaveAsync(Key, show ? "true" : "false", cancellationToken);
    }
}
