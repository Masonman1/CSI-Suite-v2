using System.Windows.Media;
using System.Windows.Shapes;

namespace PdfViewer;

internal static class PagePlate
{
    internal static Rectangle Create()
    {
        return new Rectangle
        {
            Fill = Brushes.White,
            IsHitTestVisible = false,
        };
    }
}
