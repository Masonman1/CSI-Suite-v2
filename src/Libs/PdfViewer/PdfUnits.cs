namespace PdfViewer;

internal static class PdfUnits
{
    public const double PointsPerInch = 72;
    public const double DipPerInch = 96;

    public static double ToPoints(double dips)
    {
        return dips * PointsPerInch / DipPerInch;
    }

    public static double ToDips(double points)
    {
        return points / PointsPerInch * DipPerInch;
    }
}
