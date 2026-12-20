using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class StampSource
{
    private readonly byte[] _pdf;
    private readonly DrawingImage _image;
    private readonly Size _size;

    private StampSource(byte[] pdf, DrawingImage image, Size size)
    {
        _pdf = pdf;
        _image = image;
        _size = size;
    }

    internal static StampSource From(StampEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var appearance = StampAppearance.Read(entry.Pdf);
        return new StampSource(entry.Pdf.ToArray(), appearance.Image, appearance.Size);
    }

    internal static StampSource Import(StampLibrary library, string name, byte[] file)
    {
        ArgumentNullException.ThrowIfNull(library);
        return From(library.Add(name, file));
    }

    internal Surface.StampMarkup Place(Point center)
    {
        var origin = new Point(center.X - (_size.Width / 2), center.Y - (_size.Height / 2));
        return new Surface.StampMarkup(_pdf, _image, new Rect(origin, _size));
    }
}
