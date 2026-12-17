using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class HighlightCursor
{
    private const int HotX = 2;
    private const int HotY = 30;

    internal static Cursor Marker { get; } = Create();

    internal static Cursor Choose(bool nearText)
    {
        return nearText ? ToolCursor.Text : Marker;
    }

    internal static Cursor Drag(bool freeLine)
    {
        return freeLine ? Marker : ToolCursor.Text;
    }

    private static Cursor Create()
    {
        var uri = new Uri("/PdfViewer;component/Assets/highlighter-cursor.png", UriKind.Relative);
        var info = Application.GetResourceStream(uri) ?? throw new InvalidOperationException("Highlight cursor image is missing.");
        using (info.Stream)
        {
            var decoder = new PngBitmapDecoder(info.Stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[0];
            var width = frame.PixelWidth;
            var height = frame.PixelHeight;
            var bitmap = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            var stride = width * 4;
            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);
            using var stream = new MemoryStream();
            CursorFile.Write(stream, pixels, width, height, HotX, HotY);
            stream.Position = 0;
            return new Cursor(stream);
        }
    }
}
