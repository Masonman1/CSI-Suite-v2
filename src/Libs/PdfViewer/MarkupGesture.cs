using System.Windows;

namespace PdfViewer;

internal sealed class MarkupGesture<T>
    where T : class
{
    private readonly List<T> _original = new();
    private readonly List<T> _current = new();
    private readonly Action<T, T> _replace;

    public MarkupGesture(Action<T, T> replace)
    {
        ArgumentNullException.ThrowIfNull(replace);
        _replace = replace;
    }

    public void Begin(IReadOnlyList<T> markups)
    {
        ArgumentNullException.ThrowIfNull(markups);
        _original.Clear();
        _current.Clear();
        foreach (var markup in markups)
        {
            _original.Add(markup);
            _current.Add(markup);
        }
    }

    public void Clear()
    {
        _original.Clear();
        _current.Clear();
    }

    public void Note(T current, T updated)
    {
        var index = _current.IndexOf(current);
        if (index >= 0)
        {
            _current[index] = updated;
        }
    }

    public void Restore()
    {
        for (var index = 0; index < _original.Count; index++)
        {
            var original = _original[index];
            var current = _current[index];
            if (ReferenceEquals(original, current))
            {
                continue;
            }

            _replace(current, original);
        }
    }

    public void Update(Func<T, T> update)
    {
        ArgumentNullException.ThrowIfNull(update);
        for (var index = 0; index < _original.Count; index++)
        {
            Replace(index, update(_original[index]));
        }
    }

    public void Move(Vector delta, Size pageSize, Action<T, Action<Point>> visitPoints, Func<T, Vector, T> shift)
    {
        ArgumentNullException.ThrowIfNull(visitPoints);
        ArgumentNullException.ThrowIfNull(shift);
        var dx = delta.X;
        var dy = delta.Y;
        foreach (var markup in _original)
        {
            visitPoints(markup, point =>
            {
                dx = Clamp(point.X, dx, pageSize.Width);
                dy = Clamp(point.Y, dy, pageSize.Height);
            });
        }

        var moved = new Vector(dx, dy);
        Update(markup => shift(markup, moved));
    }

    private void Replace(int index, T updated)
    {
        var current = _current[index];
        if (ReferenceEquals(current, updated))
        {
            return;
        }

        _replace(current, updated);
        _current[index] = updated;
    }

    private static double Clamp(double value, double delta, double limit)
    {
        if (value + delta < 0)
        {
            delta = -value;
        }

        if (value + delta > limit)
        {
            delta = limit - value;
        }

        return delta;
    }
}
