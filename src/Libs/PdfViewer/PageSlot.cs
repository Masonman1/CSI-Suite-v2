using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal sealed class PageSlot : Grid
{
    private Size _page;
    private double _zoom = 1;

    internal void Apply(Size page, double zoom)
    {
        if (_page != page)
        {
            _page = page;
            InvalidateMeasure();
        }

        if (_zoom != zoom)
        {
            _zoom = zoom;
            LayoutTransform = PageImageScale.ZoomTransform(zoom);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(infinite);
        }

        return _page;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var slot = new Rect(_page);
        foreach (UIElement child in InternalChildren)
        {
            child.Arrange(slot);
        }

        return _page;
    }
}
