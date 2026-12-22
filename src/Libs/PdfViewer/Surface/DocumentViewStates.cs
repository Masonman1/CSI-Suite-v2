namespace PdfViewer;

internal sealed class DocumentViewStates
{
    private readonly Dictionary<int, PageViewState> _states = [];

    public bool TryGet(int page, out PageViewState state)
    {
        return _states.TryGetValue(page, out state);
    }

    public void Write(PageViewState state)
    {
        _states[state.Page] = state;
    }

    public void Clear()
    {
        _states.Clear();
    }
}
