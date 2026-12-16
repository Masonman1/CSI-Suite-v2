using System.Windows;

namespace PdfViewer;

internal sealed class MarkupSelection
{
    private readonly List<PdfMarkup> _items = new();

    public IReadOnlyList<PdfMarkup> Items => _items;

    public void Click(Point pagePoint, IReadOnlyList<PdfMarkup> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        var hit = Hit(pagePoint, markups);
        if (hit is null)
        {
            _items.Clear();
            return;
        }

        if (!extend)
        {
            _items.Clear();
            _items.Add(hit);
            return;
        }

        Toggle(hit);
    }

    public void Rectangle(Rect pageRect, IReadOnlyList<PdfMarkup> markups, bool extend)
    {
        ArgumentNullException.ThrowIfNull(markups);
        if (!extend)
        {
            _items.Clear();
        }

        foreach (var markup in markups)
        {
            if (MarkupSession.Hits(markup, pageRect) && !_items.Contains(markup))
            {
                _items.Add(markup);
            }
        }
    }

    public void Clear()
    {
        _items.Clear();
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
}
