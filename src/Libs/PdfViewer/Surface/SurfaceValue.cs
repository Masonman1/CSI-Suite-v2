using System.Windows.Media;
using Common.Core;

namespace PdfViewer;

internal static class SurfaceValue
{
    internal static string Key(SurfaceToolKind kind, string name)
    {
        return "Surface." + kind.ToString() + "." + name;
    }

    internal static async Task<Color> LoadColorAsync(
        UIPersistence store,
        string key,
        Color fallback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stored = await store.LoadAsync(key, cancellationToken).ConfigureAwait(false);
        var missing = string.IsNullOrWhiteSpace(stored);
        var color = fallback;
        if (!missing && !SurfaceColor.TryRead(stored, out color))
        {
            color = fallback;
        }

        if (missing)
        {
            color = fallback;
            await store.SaveAsync(key, color.ToString(), cancellationToken).ConfigureAwait(false);
        }

        return color;
    }

    internal static async Task<double> LoadDoubleAsync(
        UIPersistence store,
        string key,
        double fallback,
        Func<double, bool> valid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(valid);
        var stored = await store.LoadAsync(key, cancellationToken).ConfigureAwait(false);
        var missing = string.IsNullOrWhiteSpace(stored);
        var value = fallback;
        if (!missing && (!InvariantNumber.TryRead(stored, out value) || !valid(value)))
        {
            value = fallback;
        }

        if (missing)
        {
            value = fallback;
            await store.SaveAsync(key, InvariantNumber.Text(value), cancellationToken).ConfigureAwait(false);
        }

        return value;
    }

    internal static async Task<bool> LoadBoolAsync(
        UIPersistence store,
        string key,
        bool fallback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var stored = await store.LoadAsync(key, cancellationToken).ConfigureAwait(false);
        var missing = string.IsNullOrWhiteSpace(stored);
        var value = fallback;
        if (!missing && !bool.TryParse(stored, out value))
        {
            value = fallback;
        }

        if (missing)
        {
            value = fallback;
            await store.SaveAsync(key, value.ToString(), cancellationToken).ConfigureAwait(false);
        }

        return value;
    }

    internal static async Task<string> LoadStringAsync(
        UIPersistence store,
        string key,
        string fallback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(fallback);
        var stored = await store.LoadAsync(key, cancellationToken).ConfigureAwait(false);
        var missing = string.IsNullOrWhiteSpace(stored);
        var value = fallback;
        if (!missing)
        {
            value = stored.Trim();
        }

        if (missing)
        {
            value = fallback;
            await store.SaveAsync(key, value, cancellationToken).ConfigureAwait(false);
        }

        return value;
    }
}
