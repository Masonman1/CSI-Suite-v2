using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal interface ISurfaceTool
{
    event Action<IMarkup>? Committed;

    Cursor Cursor { get; }

    void PointerDown(Point point);

    void PointerMove(Point point);

    void PointerUp(Point point);

    bool Pending => false;

    bool DoubleClick(Point point) => false;

    bool Finish() => false;

    bool CanFinish => false;

    IMarkup? Adjustable => null;

    void Adjusted()
    {
    }

    void Cancel()
    {
    }
}
