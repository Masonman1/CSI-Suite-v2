using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class CursorFile
{
    internal static Cursor FromImage(string resource, int hotX, int hotY)
    {
        var info = Application.GetResourceStream(new Uri(resource, UriKind.Relative))
            ?? throw new InvalidOperationException("Cursor image is missing.");
        using (info.Stream)
        {
            var decoder = new PngBitmapDecoder(info.Stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[0];
            var width = frame.PixelWidth;
            var height = frame.PixelHeight;
            if (width is < 1 or > 255 || height is < 1 or > 255)
            {
                throw new InvalidOperationException("Cursor image does not fit a cursor.");
            }

            var bitmap = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            var stride = width * 4;
            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);
            using var stream = new MemoryStream();
            Write(stream, pixels, width, height, hotX, hotY);
            stream.Position = 0;
            return new Cursor(stream);
        }
    }

    internal static void Write(Stream stream, byte[] pixels, int width, int height, int hotX, int hotY)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(pixels);
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        var andRow = ((width + 31) / 32) * 4;
        var xorSize = width * height * 4;
        var andSize = andRow * height;
        var imageSize = 40 + xorSize + andSize;
        writer.Write((ushort)0);
        writer.Write((ushort)2);
        writer.Write((ushort)1);
        writer.Write((byte)width);
        writer.Write((byte)height);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)hotX);
        writer.Write((ushort)hotY);
        writer.Write(imageSize);
        writer.Write(22);
        writer.Write(40);
        writer.Write(width);
        writer.Write(height * 2);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);
        writer.Write(xorSize + andSize);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        for (var y = height - 1; y >= 0; y--)
        {
            for (var x = 0; x < width; x++)
            {
                var pixel = ((y * width) + x) * 4;
                var alpha = pixels[pixel + 3];
                writer.Write((byte)(pixels[pixel] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 1] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 2] * alpha / 255));
                writer.Write(alpha);
            }
        }

        for (var y = height - 1; y >= 0; y--)
        {
            var row = new byte[andRow];
            for (var x = 0; x < width; x++)
            {
                if (pixels[(((y * width) + x) * 4) + 3] < 128)
                {
                    row[x / 8] |= (byte)(0x80 >> (x % 8));
                }
            }

            writer.Write(row);
        }

        writer.Flush();
    }
}
