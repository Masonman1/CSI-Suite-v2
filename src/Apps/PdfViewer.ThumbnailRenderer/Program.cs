using System.IO;

namespace PdfViewer.ThumbnailRenderer;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 1)
            {
                throw new ArgumentException("Expected a page number.");
            }

            if (!int.TryParse(args[0], out var page))
            {
                throw new ArgumentException("Page number must be an integer.");
            }

            using var stdin = Console.OpenStandardInput();
            using var buffer = new MemoryStream();
            stdin.CopyTo(buffer);
            var pdf = buffer.ToArray();
            if (pdf.Length == 0)
            {
                throw new ArgumentException("Expected PDF bytes on standard input.");
            }

            var rendered = PageBitmap.Render(pdf, page, BitmapDpi.Thumbnail);
            var png = ThumbnailPng.Encode(rendered.Image);
            using var stdout = Console.OpenStandardOutput();
            stdout.Write(png, 0, png.Length);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.Write(ex.Message);
            return 1;
        }
    }
}
