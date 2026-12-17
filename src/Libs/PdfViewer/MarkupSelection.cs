using System.Windows;

namespace PdfViewer;

internal class MarkupSelection<T>
    where T : class
{
    private readonly List<T> _items = new();
    private readonly Func<T, Point, bool> _hitsPoint;
    private readonly Func<T, Rect, bool> _hitsRect;

    public MarkupSelection(Func<T, Point, bool> hitsPoint, Func<T, Rect, bool> hitsRect)
    {
        ArgumentNullException.ThrowIfNull(hitsPoint);
        ArgumentNullException.ThrowIfNull(hitsRect);
        _hitsPoint = hitsPoint;
        _hitsRect = hitsRect;
    }

    public IReadOnlyList<T> Items => _items;

    public bool Click(Point pagePoint, IReadOnlyList<T> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        var hit = Hit(pagePoint, markups);
        if (hit is null)
        {
            return Clear();
        }

        return Select(hit, extend);
    }

    public bool Select(T item, bool extend)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!extend)
        {
            _items.Clear();
            _items.Add(item);
            return true;
        }

        Toggle(item);
        return true;
    }

    public bool Rectangle(Rect pageRect, IReadOnlyList<T> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        var next = new List<T>();
        if (extend)
        {
            next.AddRange(_items);
        }

        var hit = false;
        foreach (var markup in markups)
        {
            if (_hitsRect(markup, pageRect) && !next.Contains(markup))
            {
                next.Add(markup);
                hit = true;
            }
        }

        if (Same(_items, next))
        {
            return hit;
        }

        _items.Clear();
        _items.AddRange(next);
        return true;
    }

    public bool Clear()
    {
        if (_items.Count == 0)
        {
            return false;
        }

        _items.Clear();
        return true;
    }

    public void Replace(T current, T updated)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(updated);
        var index = _items.IndexOf(current);
        if (index >= 0)
        {
            _items[index] = updated;
        }
    }

    public bool Remove(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var index = _items.IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);
        return true;
    }

    public IReadOnlyList<T> Take()
    {
        var copy = _items.ToArray();
        _items.Clear();
        return copy;
    }

    public T? Hit(Point pagePoint, IReadOnlyList<T> markups)
    {
        return Hit(pagePoint, markups, _hitsPoint);
    }

    internal static TItem? Hit<TItem>(Point pagePoint, IReadOnlyList<TItem> markups, Func<TItem, Point, bool> hits)
        where TItem : class
    {
        ArgumentNullException.ThrowIfNull(markups);
        ArgumentNullException.ThrowIfNull(hits);
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            if (hits(markups[index], pagePoint))
            {
                return markups[index];
            }
        }

        return null;
    }

    private void Toggle(T markup)
    {
        var index = _items.IndexOf(markup);
        if (index >= 0)
        {
            _items.RemoveAt(index);
            return;
        }

        _items.Add(markup);
    }

    private static bool Same(IReadOnlyList<T> left, IReadOnlyList<T> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!ReferenceEquals(left[index], right[index]))
            {
                return false;
            }
        }

        return true;
    }
}

internal sealed class MarkupSelection : MarkupSelection<PdfMarkup>
{
    public MarkupSelection()
        : base(MarkupSession.Hits, MarkupSession.Hits)
    {
    }
}
