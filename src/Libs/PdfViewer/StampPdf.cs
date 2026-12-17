using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class StampPdf
{
    internal static byte[] FromPng(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        return Document(Read(png));
    }

    private static PngPixels Read(byte[] png)
    {
        using var stream = new MemoryStream(png, writable: false);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0)
        {
            throw new InvalidDataException("PNG has no image.");
        }

        var frame = decoder.Frames[0];
        if (frame.PixelWidth < 1 || frame.PixelHeight < 1)
        {
            throw new InvalidDataException("PNG has no image.");
        }

        BitmapSource source = frame;
        if (frame.Format != PixelFormats.Bgra32)
        {
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            source = converted;
        }

        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        return new PngPixels(source.PixelWidth, source.PixelHeight, pixels);
    }

    private static byte[] Document(PngPixels pixels)
    {
        var width = PdfUnits.ToPoints(pixels.Width).ToString("R", CultureInfo.InvariantCulture);
        var height = PdfUnits.ToPoints(pixels.Height).ToString("R", CultureInfo.InvariantCulture);
        var rgb = Flate(Rgb(pixels));
        var alpha = Flate(Alpha(pixels));
        var content = Encoding.ASCII.GetBytes("q\n" + width + " 0 0 " + height + " 0 0 cm\n/Im0 Do\nQ\n");
        using var output = new MemoryStream();
        Ascii(output, "%PDF-1.4\n");
        var offsets = new long[6];
        offsets[0] = output.Position;
        Ascii(output, "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        offsets[1] = output.Position;
        Ascii(output, "2 0 obj\n<< /Type /Pages /Count 1 /Kids [3 0 R] >>\nendobj\n");
        offsets[2] = output.Position;
        Ascii(output, "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + width + " " + height + "] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>\nendobj\n");
        offsets[3] = output.Position;
        Ascii(output, "4 0 obj\n<< /Type /XObject /Subtype /Image /Width " + pixels.Width.ToString(CultureInfo.InvariantCulture) + " /Height " + pixels.Height.ToString(CultureInfo.InvariantCulture) + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length " + rgb.Length.ToString(CultureInfo.InvariantCulture) + " /SMask 6 0 R >>\nstream\n");
        output.Write(rgb, 0, rgb.Length);
        Ascii(output, "\nendstream\nendobj\n");
        offsets[4] = output.Position;
        Ascii(output, "5 0 obj\n<< /Length " + content.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
        output.Write(content, 0, content.Length);
        Ascii(output, "\nendstream\nendobj\n");
        offsets[5] = output.Position;
        Ascii(output, "6 0 obj\n<< /Type /XObject /Subtype /Image /Width " + pixels.Width.ToString(CultureInfo.InvariantCulture) + " /Height " + pixels.Height.ToString(CultureInfo.InvariantCulture) + " /ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode /Length " + alpha.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
        output.Write(alpha, 0, alpha.Length);
        Ascii(output, "\nendstream\nendobj\n");
        var xref = output.Position;
        Ascii(output, "xref\n0 7\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            Ascii(output, offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        Ascii(output, "trailer\n<< /Size 7 /Root 1 0 R >>\nstartxref\n" + xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
        return output.ToArray();
    }

    private static byte[] Rgb(PngPixels pixels)
    {
        var rgb = new byte[pixels.Width * pixels.Height * 3];
        var target = 0;
        for (var y = pixels.Height - 1; y >= 0; y--)
        {
            var row = y * pixels.Width * 4;
            for (var x = 0; x < pixels.Width; x++)
            {
                var pixel = row + (x * 4);
                rgb[target++] = pixels.Bytes[pixel + 2];
                rgb[target++] = pixels.Bytes[pixel + 1];
                rgb[target++] = pixels.Bytes[pixel];
            }
        }

        return rgb;
    }

    private static byte[] Alpha(PngPixels pixels)
    {
        var alpha = new byte[pixels.Width * pixels.Height];
        var target = 0;
        for (var y = pixels.Height - 1; y >= 0; y--)
        {
            var row = y * pixels.Width * 4;
            for (var x = 0; x < pixels.Width; x++)
            {
                alpha[target++] = pixels.Bytes[row + (x * 4) + 3];
            }
        }

        return alpha;
    }

    private static byte[] Flate(byte[] data)
    {
        using var output = new MemoryStream();
        output.WriteByte(0x78);
        output.WriteByte(0x9C);
        using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(data, 0, data.Length);
        }

        var sum = Adler(data);
        output.WriteByte((byte)(sum >> 24));
        output.WriteByte((byte)(sum >> 16));
        output.WriteByte((byte)(sum >> 8));
        output.WriteByte((byte)sum);
        return output.ToArray();
    }

    private static uint Adler(byte[] data)
    {
        const uint modulus = 65521;
        uint a = 1;
        uint b = 0;
        foreach (var value in data)
        {
            a = (a + value) % modulus;
            b = (b + a) % modulus;
        }

        return (b << 16) | a;
    }

    private static void Ascii(Stream output, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        output.Write(bytes, 0, bytes.Length);
    }

    private readonly struct PngPixels
    {
        public PngPixels(int width, int height, byte[] bytes)
        {
            Width = width;
            Height = height;
            Bytes = bytes;
        }

        public int Width { get; }

        public int Height { get; }

        public byte[] Bytes { get; }
    }
}
