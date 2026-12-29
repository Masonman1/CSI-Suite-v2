using System.Globalization;
using System.IO;
using System.Text;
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
        return ImportAndSave(
            dest.Handle,
            src.Handle,
            null,
            index,
            "The PDF pages could not be inserted.",
            "PDFium could not save the inserted pages.");
    }

    public static byte[] Copy(byte[] pdf, IReadOnlyList<int> identities)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(identities);
        if (identities.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(identities));
        }

        PdfLibrary.EnsureInitialized();
        using var source = PdfMemDocument.Open(pdf);
        var pageCount = fpdfview.FPDF_GetPageCount(source.Handle);
        var destination = fpdf_edit.FPDF_CreateNewDocument() ?? throw new InvalidOperationException("PDFium could not create the extracted document.");
        try
        {
            return ImportAndSave(
                destination,
                source.Handle,
                Range(identities, pageCount),
                0,
                "The PDF pages could not be extracted.",
                "PDFium could not save the extracted pages.");
        }
        finally
        {
            fpdfview.FPDF_CloseDocument(destination);
        }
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

    private static byte[] ImportAndSave(
        FpdfDocumentT destination,
        FpdfDocumentT source,
        string? range,
        int index,
        string importFailure,
        string saveFailure)
    {
        if (fpdf_ppo.FPDF_ImportPages(destination, source, range!, index) == 0)
        {
            throw new InvalidDataException(importFailure);
        }

        return PdfFileWriter.SaveCopy(destination, saveFailure);
    }

    private static string Range(IReadOnlyList<int> identities, int pageCount)
    {
        var text = new StringBuilder();
        for (var index = 0; index < identities.Count; index++)
        {
            var identity = identities[index];
            if (identity < 1 || identity > pageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(identities));
            }

            if (index > 0)
            {
                text.Append(',');
            }

            text.Append(identity.ToString(CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }
}
