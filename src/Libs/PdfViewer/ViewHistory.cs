namespace PdfViewer;

internal readonly record struct ViewState(int Page, double Zoom, double HorizontalOffset, double VerticalOffset);

internal sealed class ViewHistory
{
    public const int Limit = 32;

    private readonly List<ViewState> _back = [];
    private readonly List<ViewState> _forward = [];
    private bool _suppress;

    public void Remember(ViewState state)
    {
        if (_suppress)
        {
            return;
        }

        Push(_back, state);
        _forward.Clear();
    }

    public void Clear()
    {
        _back.Clear();
        _forward.Clear();
    }

    public void Without(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _suppress = true;
        try
        {
            action();
        }
        finally
        {
            _suppress = false;
        }
    }

    public bool TryTravel(bool back, ViewState current, out ViewState target)
    {
        var source = back ? _back : _forward;
        var destination = back ? _forward : _back;
        if (source.Count == 0)
        {
            target = default;
            return false;
        }

        target = source[^1];
        source.RemoveAt(source.Count - 1);
        Push(destination, current);
        return true;
    }

    private static void Push(List<ViewState> stack, ViewState state)
    {
        stack.Add(state);
        if (stack.Count > Limit)
        {
            stack.RemoveAt(0);
        }
    }
}
