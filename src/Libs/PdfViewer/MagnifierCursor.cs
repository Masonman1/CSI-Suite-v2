using System.IO;
using System.Windows.Input;

namespace PdfViewer;

internal static class MagnifierCursor
{
    private static readonly List<MemoryStream> Streams = [];

    internal static Cursor ZoomIn { get; } = Create(true);

    internal static Cursor ZoomOut { get; } = Create(false);

    private static Cursor Create(bool zoomIn)
    {
        const int size = 32;
        var pixels = new byte[size * size * 4];
        Draw(pixels, size, zoomIn);
        var stream = new MemoryStream();
        Write(stream, pixels, size, 10, 10);
        stream.Position = 0;
        Streams.Add(stream);
        return new Cursor(stream);
    }

    private static void Draw(byte[] pixels, int size, bool zoomIn)
    {
        const int center = 10;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x - center;
                var dy = y - center;
                var distance = Math.Sqrt((dx * dx) + (dy * dy));
                var onHandle = Math.Abs((x - 16) - (y - 16)) <= 1 && x is >= 15 and <= 28 && y is >= 15 and <= 28;
                byte blue = 0;
                byte green = 0;
                byte red = 0;
                byte alpha = 0;
                if (distance <= 8)
                {
                    alpha = 255;
                    var symbol = Math.Abs(dy) <= 1 && Math.Abs(dx) <= 3;
                    if (zoomIn)
                    {
                        symbol = symbol || (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 3);
                    }

                    if (distance < 6.2 && !symbol)
                    {
                        blue = 255;
                        green = 255;
                        red = 255;
                    }
                }
                else if (onHandle)
                {
                    alpha = 255;
                }

                var pixel = ((y * size) + x) * 4;
                pixels[pixel] = blue;
                pixels[pixel + 1] = green;
                pixels[pixel + 2] = red;
                pixels[pixel + 3] = alpha;
            }
        }
    }

    private static void Write(Stream stream, byte[] pixels, int size, int hotX, int hotY)
    {
        var writer = new BinaryWriter(stream);
        var andRow = ((size + 31) / 32) * 4;
        var xorSize = size * size * 4;
        var andSize = andRow * size;
        var imageSize = 40 + xorSize + andSize;
        writer.Write((ushort)0);
        writer.Write((ushort)2);
        writer.Write((ushort)1);
        writer.Write((byte)size);
        writer.Write((byte)size);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)hotX);
        writer.Write((ushort)hotY);
        writer.Write(imageSize);
        writer.Write(22);
        writer.Write(40);
        writer.Write(size);
        writer.Write(size * 2);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);
        writer.Write(xorSize + andSize);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        for (var y = size - 1; y >= 0; y--)
        {
            for (var x = 0; x < size; x++)
            {
                var pixel = ((y * size) + x) * 4;
                var alpha = pixels[pixel + 3];
                writer.Write((byte)(pixels[pixel] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 1] * alpha / 255));
                writer.Write((byte)(pixels[pixel + 2] * alpha / 255));
                writer.Write(alpha);
            }
        }

        for (var y = size - 1; y >= 0; y--)
        {
            var row = new byte[andRow];
            for (var x = 0; x < size; x++)
            {
                if (pixels[(((y * size) + x) * 4) + 3] < 128)
                {
                    row[x / 8] |= (byte)(0x80 >> (x % 8));
                }
            }

            writer.Write(row);
        }

        writer.Flush();
    }
}
