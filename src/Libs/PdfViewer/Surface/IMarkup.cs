using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal interface IMarkup
{
    Rect Bounds { get; }

    bool HitTest(Point point);

    void Draw(DrawingContext context);

    DrawingGroup Adorners();
}
