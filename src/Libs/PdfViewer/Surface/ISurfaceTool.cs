using System.Windows;

namespace PdfViewer;

internal interface ISurfaceTool
{
    event Action<IMarkup>? Committed;

    void PointerDown(Point point);

    void PointerMove(Point point);

    void PointerUp(Point point);

    bool Pending => false;

    bool DoubleClick(Point point) => false;

    bool Finish() => false;

    void Cancel()
    {
    }
}
