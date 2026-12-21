using System.Windows;

namespace PdfViewer;

internal sealed class BandOffset
{
    public double Value { get; private set; }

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

    public IReadOnlyList<Rect> Apply(IReadOnlyList<Rect> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        var shifted = new Rect[bands.Count];
        var offset = new Vector(0, Value);
        for (var index = 0; index < bands.Count; index++)
        {
            shifted[index] = Rect.Offset(bands[index], offset);
        }

        return shifted;
    }
}
