using System.Windows;

namespace PdfViewer;

internal interface ISurfaceTool
{
    void PointerDown(Point point);

    void PointerMove(Point point);

    void PointerUp(Point point);

    bool Pending => false;

    void Cancel()
    {
    }
}
