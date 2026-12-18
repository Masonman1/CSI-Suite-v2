using System.Windows.Media;
using PdfLibrary.Document;
using PdfLibrary.Rendering.Wpf;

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

    public void Render(PdfPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        var drawing = page.RenderToDrawing(VectorPage.DipScale);
        using var context = Content.Open();
        context.DrawDrawing(drawing);
    }
}
