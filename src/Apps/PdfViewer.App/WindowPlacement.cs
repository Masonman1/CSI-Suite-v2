using System.Globalization;
using Common.Core;

namespace PdfViewer.App;

public sealed class WindowPlacement
{
    public const double DefaultWidth = 960;
    public const double DefaultHeight = 720;

    private const string LeftKey = "Left";
    private const string TopKey = "Top";
    private const string WidthKey = "Width";
    private const string HeightKey = "Height";
    private const string StateKey = "WindowState";

    public double Left { get; private set; }

    public double Top { get; private set; }

    public double Width { get; private set; } = DefaultWidth;

    public double Height { get; private set; } = DefaultHeight;

    public string State { get; private set; } = string.Empty;

    public bool HasPosition { get; private set; }

    public async Task LoadAsync(UIPersistence store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var left = await store.LoadAsync(LeftKey, cancellationToken);
        var top = await store.LoadAsync(TopKey, cancellationToken);
        var width = await store.LoadAsync(WidthKey, cancellationToken);
        var height = await store.LoadAsync(HeightKey, cancellationToken);
        var state = await store.LoadAsync(StateKey, cancellationToken);

        if (TryRead(left, out var storedLeft) && TryRead(top, out var storedTop))
        {
            Left = storedLeft;
            Top = storedTop;
            HasPosition = true;
        }

        if (TryRead(width, out var storedWidth) && storedWidth > 0)
        {
            Width = storedWidth;
        }

        if (TryRead(height, out var storedHeight) && storedHeight > 0)
        {
            Height = storedHeight;
        }

        State = state;
    }

    public async Task SaveAsync(
        UIPersistence store,
        double left,
        double top,
        double width,
        double height,
        string state,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(state);
        if (!double.IsFinite(left))
        {
            throw new ArgumentOutOfRangeException(nameof(left));
        }

        if (!double.IsFinite(top))
        {
            throw new ArgumentOutOfRangeException(nameof(top));
        }

        if (!double.IsFinite(width) || width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (!double.IsFinite(height) || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        await store.SaveAsync(LeftKey, Text(left), cancellationToken);
        await store.SaveAsync(TopKey, Text(top), cancellationToken);
        await store.SaveAsync(WidthKey, Text(width), cancellationToken);
        await store.SaveAsync(HeightKey, Text(height), cancellationToken);
        await store.SaveAsync(StateKey, state, cancellationToken);
    }

    private static string Text(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static bool TryRead(string stored, out double value) =>
        double.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value);
}
