using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal interface IMarkup
{
    Rect Bounds { get; }

    bool HitTest(Point point);

    bool HitsHandle(Point point);

    void Translate(Vector offset);

    void Draw(DrawingContext context);

    DrawingGroup Adorners();
}
