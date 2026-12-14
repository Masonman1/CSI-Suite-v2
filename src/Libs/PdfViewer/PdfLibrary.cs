using PDFiumCore;

namespace PdfViewer;

internal static class PdfLibrary
{
    public const double PointsPerInch = 72;
    public const double DipPerInch = 96;

    private static int _state;

    public static double ToPoints(double dips)
    {
        return dips * PointsPerInch / DipPerInch;
    }

    // PDFium requires one process-wide init. Callers close documents only.
    public static void EnsureInitialized()
    {
        if (Interlocked.Exchange(ref _state, 1) == 0)
        {
            fpdfview.FPDF_InitLibrary();
        }
    }
}
