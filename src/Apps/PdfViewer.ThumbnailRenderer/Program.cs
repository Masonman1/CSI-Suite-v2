using System.IO;

namespace PdfViewer.ThumbnailRenderer;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 2)
            {
                throw new ArgumentException("Expected a PDF path and a page number.");
            }

            if (!int.TryParse(args[1], out var page))
            {
                throw new ArgumentException("Page number must be an integer.");
            }

            var pdf = File.ReadAllBytes(args[0]);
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
