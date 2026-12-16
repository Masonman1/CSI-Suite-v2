namespace Common.Core;

public sealed class WindowPlacement
{
    private const string LeftKey = "Left";
    private const string TopKey = "Top";
    private const string WidthKey = "Width";
    private const string HeightKey = "Height";
    private const string StateKey = "WindowState";

    public double Left { get; private set; }

    public double Top { get; private set; }

    public double Width { get; private set; } = WindowSize.Width;

    public double Height { get; private set; } = WindowSize.Height;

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

        if (InvariantNumber.TryRead(left, out var storedLeft) && InvariantNumber.TryRead(top, out var storedTop))
        {
            Left = storedLeft;
            Top = storedTop;
            HasPosition = true;
        }

        if (InvariantNumber.TryRead(width, out var storedWidth) && storedWidth > 0)
        {
            Width = storedWidth;
        }

        if (InvariantNumber.TryRead(height, out var storedHeight) && storedHeight > 0)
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

        await store.SaveAsync(LeftKey, InvariantNumber.Text(left), cancellationToken);
        await store.SaveAsync(TopKey, InvariantNumber.Text(top), cancellationToken);
        await store.SaveAsync(WidthKey, InvariantNumber.Text(width), cancellationToken);
        await store.SaveAsync(HeightKey, InvariantNumber.Text(height), cancellationToken);
        await store.SaveAsync(StateKey, state, cancellationToken);
    }
}
