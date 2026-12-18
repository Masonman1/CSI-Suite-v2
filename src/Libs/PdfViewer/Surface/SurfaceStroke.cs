using System.Windows.Media;

namespace PdfViewer;

internal readonly struct SurfaceStroke
{
    public const double FallbackThickness = 3;

    public static Color FallbackColor => Colors.Red;

    public SurfaceStroke(Color color, double thickness)
    {
        if (!IsThickness(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness));
        }

        Color = color;
        Thickness = thickness;
    }

    public Color Color { get; }

    public double Thickness { get; }

    public static bool IsThickness(double thickness)
    {
        return double.IsFinite(thickness) && thickness > 0;
    }

    public Pen CreatePen()
    {
        var brush = new SolidColorBrush(Color);
        brush.Freeze();
        var pen = new Pen(brush, Thickness);
        pen.Freeze();
        return pen;
    }
}
