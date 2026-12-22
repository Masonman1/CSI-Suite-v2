using System.Windows;
using System.Windows.Input;

namespace PdfViewer;

internal sealed class SurfacePointerTool : ISurfaceTool
{
    public event Action<IMarkup>? Committed;

    internal static Cursor Declared => Cursors.Arrow;

    public Cursor Cursor => Declared;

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
