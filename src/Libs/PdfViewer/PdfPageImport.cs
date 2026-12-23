using System.IO;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfPageImport
{
    public static byte[] Append(byte[] destination, byte[] source)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(source);
        using var dest = PdfMemDocument.Open(destination);
        using var src = PdfMemDocument.Open(source);
        var index = fpdfview.FPDF_GetPageCount(dest.Handle);
        if (fpdf_ppo.FPDF_ImportPages(dest.Handle, src.Handle, null!, index) == 0)
        {
            throw new InvalidDataException("The PDF pages could not be inserted.");
        }

        return PdfFileWriter.SaveCopy(dest.Handle, "PDFium could not save the inserted pages.");
    }

    public static int PageCount(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        using var document = PdfMemDocument.Open(pdf);
        return fpdfview.FPDF_GetPageCount(document.Handle);
    }

    public static IReadOnlyList<PdfBookmark> Bookmarks(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        using var document = PdfMemDocument.Open(pdf);
        return PdfOutline.Read(document.Handle);
    }
}
