namespace PdfViewer;

internal static class CadRenderScale
{
    public const double Default = 0.5;
    public const double Step = 0.1;
    public const double Minimum = 0.1;
    public const double Maximum = 1.0;

    public static double Dip => VectorPage.DipScale;

    public static double Clamp(double scale)
    {
        if (!double.IsFinite(scale))
        {
            return Default;
        }

        var stepped = Math.Round(scale, 1, MidpointRounding.AwayFromZero);
        return Math.Clamp(stepped, Minimum, Maximum);
    }

    public static double StepBy(double scale, int direction)
    {
        return Clamp(scale + (direction * Step));
    }
}
