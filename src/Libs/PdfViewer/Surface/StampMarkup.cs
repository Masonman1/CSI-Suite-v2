using System.Windows;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal sealed class StampMarkup : IMarkup
{
    private readonly byte[] _pdf;
    private readonly DrawingImage _image;
    private Rect _bounds;

    public StampMarkup(byte[] pdf, DrawingImage image, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(image);
        if (pdf.Length == 0)
        {
            throw new ArgumentException("Stamp PDF is required.", nameof(pdf));
        }

        if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentException("Stamp bounds are required.", nameof(bounds));
        }

        _pdf = pdf.ToArray();
        _image = image;
        _bounds = bounds;
    }

    public Rect Bounds => _bounds;

    internal byte[] Pdf => _pdf.ToArray();

    public bool HitTest(Point point)
    {
        return _bounds.Width > 0 && _bounds.Height > 0 && _bounds.Contains(point);
    }

    public bool HitsHandle(Point point)
    {
        return false;
    }

    public void Translate(Vector offset)
    {
        _bounds = Rect.Offset(_bounds, offset);
    }

    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawImage(_image, _bounds);
    }

    public DrawingGroup Adorners()
    {
        var group = new DrawingGroup();
        using var context = group.Open();
        var pen = new Pen(
            OverlayResources.Get<SolidColorBrush>(OverlayResources.SelectionKey),
            OverlayResources.Get<double>(OverlayResources.PenWidthKey));
        pen.Freeze();
        context.DrawRectangle(null, pen, _bounds);
        return group;
    }

    internal static StampMarkup Restore(Rect bounds, byte[] pdf)
    {
        var appearance = StampAppearance.Read(pdf);
        return new StampMarkup(pdf, appearance.Image, bounds);
    }
}
