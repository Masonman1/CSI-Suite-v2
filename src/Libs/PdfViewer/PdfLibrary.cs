using PDFiumCore;

namespace PdfViewer;

internal static class PdfLibrary
{
    private static readonly Lazy<bool> Initialized = new(Initialize);

    // PDFium requires one process-wide init. Callers close documents only.
    public static void EnsureInitialized()
    {
        _ = Initialized.Value;
    }

    private static bool Initialize()
    {
        fpdfview.FPDF_InitLibrary();
        return true;
    }
}
