using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal sealed class ThumbnailInsertBar : Adorner
{
    private readonly Brush _brush;
    private Rect _bar;

    public ThumbnailInsertBar(UIElement adorned, Brush brush)
        : base(adorned)
    {
        ArgumentNullException.ThrowIfNull(brush);
        _brush = brush;
        IsHitTestVisible = false;
    }

    public void Show(Rect bar)
    {
        _bar = bar;
        InvalidateVisual();
    }

    public void Hide()
    {
        _bar = Rect.Empty;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_bar.IsEmpty || _bar.Width <= 0 || _bar.Height <= 0)
        {
            return;
        }

        drawingContext.DrawRectangle(_brush, null, _bar);
    }
}
