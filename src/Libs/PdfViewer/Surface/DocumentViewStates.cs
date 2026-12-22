namespace PdfViewer;

internal sealed class DocumentViewStates
{
    private readonly Dictionary<int, PageViewState> _states = [];

    public event Action<int>? Changed;

    public bool TryGet(int page, out PageViewState state)
    {
        return _states.TryGetValue(page, out state);
    }

    public void Write(PageViewState state)
    {
        _states[state.Page] = state;
        Changed?.Invoke(state.Page);
    }

    public void Clear()
    {
        _states.Clear();
    }
}
