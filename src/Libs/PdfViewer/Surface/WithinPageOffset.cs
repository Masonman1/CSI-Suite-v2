namespace PdfViewer;

internal static class WithinPageOffset
{
    public static double Clamp(double offset, double pageHeight)
    {
        if (!double.IsFinite(offset) || offset <= 0)
        {
            return 0;
        }

        if (!double.IsFinite(pageHeight) || pageHeight <= 0)
        {
            return offset;
        }

        return offset > pageHeight ? pageHeight : offset;
    }
}
