using System.Windows;

namespace PdfViewer;

internal sealed class BandOffset
{
    public const double Center = 0.5;

    public double Value { get; private set; } = Center;

    public static bool IsValue(double value)
    {
        return double.IsFinite(value);
    }

    public bool TrySet(double value)
    {
        if (!IsValue(value))
        {
            return false;
        }

        Value = value;
        return true;
    }

    public Rect Apply(Rect band)
    {
        var shift = (Value - Center) * band.Height;
        return Rect.Offset(band, new Vector(0, shift));
    }
}
