using System.IO;
using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class StampAppearance
{
    internal static (DrawingImage Image, Size Size) Read(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        var path = Path.Combine(Path.GetTempPath(), "csi-stamp-" + Guid.NewGuid().ToString("N") + ".pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            using var page = new VectorPage();
            page.Open(path);
            if (!page.TryPage(1, out var image, out var size))
            {
                throw new InvalidDataException("Stamp PDF has no page.");
            }

            if (image.CanFreeze)
            {
                image.Freeze();
            }

            return StampContent.Apply(image, size);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
