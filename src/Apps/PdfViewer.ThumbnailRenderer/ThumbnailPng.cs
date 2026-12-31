using System.IO;
using System.Windows.Media.Imaging;

namespace PdfViewer.ThumbnailRenderer;

internal static class ThumbnailPng
{
    public static byte[] Encode(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
