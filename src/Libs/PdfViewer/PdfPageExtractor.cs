using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfPageExtractor
{
    public static byte[] Extract(byte[] pdf, IReadOnlyList<int> pageNumbers)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        RequirePages(pageNumbers);
        PdfLibrary.EnsureInitialized();
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        FpdfDocumentT? source = null;
        try
        {
            source = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null);
            if (source is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            return Extract(source, pageNumbers);
        }
        finally
        {
            if (source is not null)
            {
                fpdfview.FPDF_CloseDocument(source);
            }

            pin.Free();
        }
    }

    public static byte[] Extract(FpdfDocumentT source, IReadOnlyList<int> pageNumbers)
    {
        ArgumentNullException.ThrowIfNull(source);
        RequirePages(pageNumbers);
        var pageCount = fpdfview.FPDF_GetPageCount(source);
        foreach (var pageNumber in pageNumbers)
        {
            if (pageNumber < 1 || pageNumber > pageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNumbers));
            }
        }

        FpdfDocumentT? destination = null;
        try
        {
            destination = fpdf_edit.FPDF_CreateNewDocument();
            if (destination is null)
            {
                throw new InvalidOperationException("PDFium could not create a document.");
            }

            if (fpdf_ppo.FPDF_ImportPages(destination, source, PageRange(pageNumbers), 0) == 0)
            {
                throw new InvalidDataException(
                    $"The pages could not be imported (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            return PdfFileWriter.SaveCopy(destination, "PDFium could not save the pages.");
        }
        finally
        {
            if (destination is not null)
            {
                fpdfview.FPDF_CloseDocument(destination);
            }
        }
    }

    private static void RequirePages(IReadOnlyList<int> pageNumbers)
    {
        ArgumentNullException.ThrowIfNull(pageNumbers);
        if (pageNumbers.Count == 0)
        {
            throw new ArgumentException("Page numbers are required.", nameof(pageNumbers));
        }
    }

    private static string PageRange(IReadOnlyList<int> pageNumbers)
    {
        var range = new StringBuilder();
        for (var i = 0; i < pageNumbers.Count; i++)
        {
            if (i > 0)
            {
                range.Append(',');
            }

            range.Append(pageNumbers[i].ToString(CultureInfo.InvariantCulture));
        }

        return range.ToString();
    }
}
