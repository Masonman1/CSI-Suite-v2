using System.Windows;

namespace PdfViewer;

internal static class PageSpace
{
    public static Rect ToView(Rect pageRect, double zoom)
    {
        return new Rect(pageRect.X * zoom, pageRect.Y * zoom, pageRect.Width * zoom, pageRect.Height * zoom);
    }
}
