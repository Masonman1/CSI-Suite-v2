namespace PdfViewer;

internal readonly record struct PageViewState(int Page, double Zoom, double PanX, double PanY);

internal sealed class ViewHistory
{
    private readonly List<PageViewState> _states = [];
    private int _index = -1;

    public void Clear()
    {
        _states.Clear();
        _index = -1;
    }

    public void Push(PageViewState state)
    {
        if (_index >= 0 && _states[_index].Equals(state))
        {
            return;
        }

        var next = _index + 1;
        if (next < _states.Count)
        {
            _states.RemoveRange(next, _states.Count - next);
        }

        _states.Add(state);
        _index = _states.Count - 1;
    }

    public bool TryPrevious(out PageViewState state)
    {
        if (_index <= 0)
        {
            state = default;
            return false;
        }

        _index--;
        state = _states[_index];
        return true;
    }

    public bool TryNext(out PageViewState state)
    {
        if (_index < 0 || _index >= _states.Count - 1)
        {
            state = default;
            return false;
        }

        _index++;
        state = _states[_index];
        return true;
    }
}
