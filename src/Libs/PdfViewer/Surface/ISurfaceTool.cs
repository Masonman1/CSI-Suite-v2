using System.Windows;

namespace PdfViewer;

internal interface ISurfaceTool
{
    event Action<IMarkup>? Committed
    {
        add { }
        remove { }
    }

    void PointerDown(Point point);

    void PointerMove(Point point);

    void PointerUp(Point point);

    bool Pending => false;

    void Cancel()
    {
    }
}
