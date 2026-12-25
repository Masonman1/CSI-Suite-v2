using System.Windows;

namespace PdfViewer;

internal sealed class SinglePageStateEventArgs : EventArgs
{
    public SinglePageStateEventArgs(int page)
    {
        Page = page;
    }

    public int Page { get; }

    public DocumentSession? Session { get; set; }

    public int CurrentPage { get; set; }

    public bool Held { get; set; }

    public double Zoom { get; set; }

    public Point Center { get; set; }

    public double PageWidth { get; set; }

    public bool Text { get; set; }
}
