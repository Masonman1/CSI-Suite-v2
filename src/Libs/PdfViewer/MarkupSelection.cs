using System.Windows;

namespace PdfViewer;

internal sealed class MarkupSelection
{
    private readonly List<PdfMarkup> _items = new();

    public IReadOnlyList<PdfMarkup> Items => _items;

    public bool Click(Point pagePoint, IReadOnlyList<PdfMarkup> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        var hit = Hit(pagePoint, markups);
        if (hit is null)
        {
            return Clear();
        }

        if (!extend)
        {
            _items.Clear();
            _items.Add(hit);
            return true;
        }

        Toggle(hit);
        return true;
    }

    public bool Rectangle(Rect pageRect, IReadOnlyList<PdfMarkup> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        var next = new List<PdfMarkup>();
        if (extend)
        {
            next.AddRange(_items);
        }

        var hit = false;
        foreach (var markup in markups)
        {
            if (MarkupSession.Hits(markup, pageRect) && !next.Contains(markup))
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

    public void Replace(PdfMarkup current, PdfMarkup updated)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(updated);
        var index = _items.IndexOf(current);
        if (index >= 0)
        {
            _items[index] = updated;
        }
    }

    public IReadOnlyList<PdfMarkup> Take()
    {
        var copy = _items.ToArray();
        _items.Clear();
        return copy;
    }

    internal static PdfMarkup? Hit(Point pagePoint, IReadOnlyList<PdfMarkup> markups)
    {
        for (var index = markups.Count - 1; index >= 0; index--)
        {
            if (MarkupSession.Hits(markups[index], pagePoint))
            {
                return markups[index];
            }
        }

        return null;
    }

    private void Toggle(PdfMarkup markup)
    {
        var index = _items.IndexOf(markup);
        if (index >= 0)
        {
            _items.RemoveAt(index);
            return;
        }

        _items.Add(markup);
    }

    private static bool Same(IReadOnlyList<PdfMarkup> left, IReadOnlyList<PdfMarkup> right)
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
