namespace PdfViewer;

internal static class BitmapDpi
{
    public const double Default = 150;
    public const double Step = 25;
    public const double Minimum = 100;
    public const double Maximum = 300;
    public const int VectorBudgetMs = 2000;

    public static double Clamp(double dpi)
    {
        if (!double.IsFinite(dpi))
        {
            return Default;
        }

        var stepped = Math.Round(dpi / Step, MidpointRounding.AwayFromZero) * Step;
        return Math.Clamp(stepped, Minimum, Maximum);
    }

    public static double StepBy(double dpi, int direction)
    {
        return Clamp(dpi + (direction * Step));
    }
}
