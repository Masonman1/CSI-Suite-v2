using System.Windows;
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
    {
        Validate(page, scale);
        Kind = kind;
        Page = page;
        Position = position;
        Scale = scale;
    }

    public StampMarkup(BitmapSource image, int page, Point position, double scale)
    {
        Validate(page, scale);
        Image = Freeze(image);
        Page = page;
        Position = position;
        Scale = scale;
    }

    public StampKind? Kind { get; }

    public BitmapSource? Image { get; }

    public int Page { get; }

    public Point Position { get; }

    public double Scale { get; }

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
