using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class MarkupLayer
{
    private readonly List<IMarkup> _items = [];
    private readonly DrawingGroup _drawing = new();

    public IReadOnlyList<IMarkup> Items => _items;

    public DrawingGroup Drawing => _drawing;

    public IMarkup? HitTest(Point point)
    {
        return null;
    }

    public void Rebuild()
    {
    }
}
