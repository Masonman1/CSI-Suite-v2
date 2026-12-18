using System.Windows.Media;

namespace PdfViewer;

internal sealed class PageSurface
{
    public PageSurface()
    {
        Content = new DrawingGroup();
        Markup = new DrawingGroup();
        Overlay = new DrawingGroup();
        Transform = Transform.Identity;
    }

    public DrawingGroup Content { get; }

    public DrawingGroup Markup { get; }

    public DrawingGroup Overlay { get; }

    public Transform Transform { get; set; }
}
