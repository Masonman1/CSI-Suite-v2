using System.IO;
using System.Windows.Input;

namespace PdfViewer;

internal static class MagnifierCursor
{
    internal static Cursor ZoomIn { get; } = Create(true);

    internal static Cursor ZoomOut { get; } = Create(false);

    private static Cursor Create(bool zoomIn)
    {
        const int size = 32;
        var pixels = new byte[size * size * 4];
        Draw(pixels, size, zoomIn);
        using var stream = new MemoryStream();
        CursorFile.Write(stream, pixels, size, size, 10, 10);
        stream.Position = 0;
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

}
