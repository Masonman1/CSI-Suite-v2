using System.IO;

namespace PdfViewer;

internal static class CursorFile
{
    internal static void Write(Stream stream, byte[] pixels, int width, int height, int hotX, int hotY)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(pixels);
        var writer = new BinaryWriter(stream);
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
