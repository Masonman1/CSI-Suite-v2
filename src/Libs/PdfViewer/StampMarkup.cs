using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal enum StampKind
{
    Approved,
    Draft,
    Confidential,
    Final
}

internal sealed class StampMarkup
{
    public const double DefaultScale = 1;

    public StampMarkup(StampKind kind, int page, Point position, double scale)
        : this(kind, null, null, null, default, page, position, scale, null)
    {
    }

    public StampMarkup(BitmapSource image, int page, Point position, double scale)
        : this(null, Freeze(image), null, null, default, page, position, scale, null)
    {
    }

    public StampMarkup(byte[] pdf, DrawingImage drawing, Size pageSize, int page, Point position, double scale)
        : this(null, null, Copy(pdf), Required(drawing), pageSize, page, position, scale, null)
    {
    }

    private StampMarkup(
        StampKind? kind,
        BitmapSource? image,
        byte[]? pdf,
        DrawingImage? drawing,
        Size pageSize,
        int page,
        Point position,
        double scale,
        Size? placed)
    {
        Validate(page, scale);
        if (pdf is not null)
        {
            if (pdf.Length == 0 || drawing is null || !(pageSize.Width > 0) || !(pageSize.Height > 0))
            {
                throw new ArgumentException("Stamp PDF is required.", nameof(pdf));
            }
        }
        else if (drawing is not null)
        {
            throw new ArgumentException("Stamp PDF is required.", nameof(pdf));
        }

        if (placed is Size size && (!(size.Width > 0) || !(size.Height > 0)))
        {
            throw new ArgumentOutOfRangeException(nameof(placed));
        }

        Kind = kind;
        Image = image;
        Pdf = pdf;
        Drawing = drawing;
        PageSize = pageSize;
        Page = page;
        Position = position;
        Scale = scale;
        PlacedSize = placed;
    }

    public StampKind? Kind { get; }

    public BitmapSource? Image { get; }

    public byte[]? Pdf { get; }

    public DrawingImage? Drawing { get; }

    public Size PageSize { get; }

    internal Size? PlacedSize { get; }

    public int Page { get; }

    public Point Position { get; }

    public double Scale { get; }

    public StampMarkup With(Vector delta)
    {
        return new StampMarkup(
            Kind,
            Image,
            Pdf,
            Drawing,
            PageSize,
            Page,
            new Point(Position.X + delta.X, Position.Y + delta.Y),
            Scale,
            PlacedSize);
    }

    public StampMarkup With(MarkupHandle handle, Vector delta, Size pageSize)
    {
        var box = StampMarkupLayout.BoundsMarkup(this);
        var resized = box.With(handle, delta, pageSize);
        var bounds = new Rect(resized.Start, resized.End);
        return new StampMarkup(Kind, Image, Pdf, Drawing, PageSize, Page, bounds.TopLeft, Scale, bounds.Size);
    }

    internal bool HasHandle(MarkupHandle handle)
    {
        return handle is MarkupHandle.North
            or MarkupHandle.East
            or MarkupHandle.South
            or MarkupHandle.West
            or MarkupHandle.NorthEast
            or MarkupHandle.NorthWest
            or MarkupHandle.SouthEast
            or MarkupHandle.SouthWest;
    }

    internal static BitmapSource Freeze(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.PixelWidth < 1 || image.PixelHeight < 1)
        {
            throw new ArgumentException("Image pixels are required.", nameof(image));
        }

        if (image.IsFrozen)
        {
            return image;
        }

        var copy = (BitmapSource)image.Clone();
        copy.Freeze();
        return copy;
    }

    internal static bool IsScale(double scale)
    {
        return !double.IsNaN(scale) && !double.IsInfinity(scale) && scale > 0;
    }

    private static byte[] Copy(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        return pdf.ToArray();
    }

    private static DrawingImage Required(DrawingImage drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing;
    }

    private static void Validate(int page, double scale)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (!IsScale(scale))
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }
    }
}
