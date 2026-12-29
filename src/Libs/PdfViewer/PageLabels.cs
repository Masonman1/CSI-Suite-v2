using PDFiumCore;

namespace PdfViewer;

internal static class PageLabels
{
    public static IReadOnlyList<string> Read(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        using var document = PdfMemDocument.Open(pdf);
        var count = fpdfview.FPDF_GetPageCount(document.Handle);
        if (count <= 0)
        {
            return [];
        }

        var labels = new string[count];
        for (var index = 0; index < count; index++)
        {
            labels[index] = PdfText.Read((buffer, length) => fpdf_doc.FPDF_GetPageLabel(document.Handle, index, buffer, length));
        }

        return labels;
    }
}
