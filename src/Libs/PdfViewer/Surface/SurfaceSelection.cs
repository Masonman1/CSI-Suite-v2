using System.Windows.Media;

namespace PdfViewer;

internal sealed class SurfaceSelection
{
    public IMarkup? Selected { get; private set; }

    public void Select(IMarkup markup, DrawingGroup adorners)
    {
        ArgumentNullException.ThrowIfNull(markup);
        ArgumentNullException.ThrowIfNull(adorners);
        Selected = markup;
        Show(adorners);
    }

    public void Clear(DrawingGroup adorners)
    {
        ArgumentNullException.ThrowIfNull(adorners);
        Selected = null;
        Show(adorners);
    }

    public void Show(DrawingGroup adorners)
    {
        ArgumentNullException.ThrowIfNull(adorners);
        using var context = adorners.Open();
        if (Selected is null)
        {
            return;
        }

        var drawn = Selected.Adorners();
        foreach (var child in drawn.Children)
        {
            context.DrawDrawing(child);
        }
    }
}
