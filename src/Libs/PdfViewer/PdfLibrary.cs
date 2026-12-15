using PDFiumCore;

namespace PdfViewer;

internal static class PdfLibrary
{
    private static int _state;

    // PDFium requires one process-wide init. Callers close documents only.
    public static void EnsureInitialized()
    {
        if (Interlocked.Exchange(ref _state, 1) == 0)
        {
            fpdfview.FPDF_InitLibrary();
        }
    }
}
