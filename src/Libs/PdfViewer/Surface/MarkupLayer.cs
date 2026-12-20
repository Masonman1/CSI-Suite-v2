using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupLayer
{
    private readonly List<IMarkup> _items = [];
    private readonly DrawingGroup _drawing = new();
    private readonly DrawingGroup _highlights = new();
    private readonly DrawingGroup _marks = new();

    public IReadOnlyList<IMarkup> Items => _items;

    public DrawingGroup Drawing => _drawing;

    public DrawingGroup Highlights => _highlights;

    public DrawingGroup Marks => _marks;

    public void Add(IMarkup item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    public bool Remove(IMarkup item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_items.Remove(item))
        {
            return false;
        }

        Rebuild();
        return true;
    }

    public void Clear()
    {
        _items.Clear();
        Rebuild();
    }

    public IMarkup? HitTest(Point point)
    {
        for (var index = _items.Count - 1; index >= 0; index--)
        {
            var item = _items[index];
            if (item.HitTest(point))
            {
                return item;
            }
        }

        return null;
    }

    public void Rebuild()
    {
        using (var context = _drawing.Open())
        {
            foreach (var item in _items)
            {
                item.Draw(context);
            }
        }

        using (var highlights = _highlights.Open())
        {
            foreach (var item in _items)
            {
                if (item is HighlightMarkup)
                {
                    item.Draw(highlights);
                }
            }
        }

        using (var marks = _marks.Open())
        {
            foreach (var item in _items)
            {
                if (item is not HighlightMarkup)
                {
                    item.Draw(marks);
                }
            }
        }
    }
}
