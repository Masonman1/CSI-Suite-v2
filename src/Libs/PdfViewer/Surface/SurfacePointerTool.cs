using System.Windows;

namespace PdfViewer;

internal sealed class SurfacePointerTool : ISurfaceTool
{
    public event Action<IMarkup>? Committed;

    public void PointerDown(Point point)
    {
    }

    public void PointerMove(Point point)
    {
    }

    public void PointerUp(Point point)
    {
    }
}
