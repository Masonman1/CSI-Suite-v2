using System.Windows.Media.Imaging;

namespace PdfViewer;

internal sealed class ThumbnailReadyEventArgs : EventArgs
{
    public ThumbnailReadyEventArgs(int page, BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Page = page;
        Image = image;
    }

    public int Page { get; }

    public BitmapSource Image { get; }
}
