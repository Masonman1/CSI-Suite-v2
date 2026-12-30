using System.Windows;

namespace PdfViewer;

internal sealed class ContinuousPageItem
{
    public ContinuousPageItem(int page, Size size)
    {
        Page = page;
        Size = size;
    }

    public int Page { get; }

    public Size Size { get; set; }
}
