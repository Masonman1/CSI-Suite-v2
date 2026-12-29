using System.IO;
using System.Windows;
using PdfLibrary.Document;
using PdfLibrary.Structure;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfCropRewrite
{
    internal const double MinimumSize = 1;

    private const int FirstPage = 1;

    public static byte[] Rewrite(byte[] pdf, int page, Rect crop)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (page < FirstPage)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        var bounds = ToPdf(pdf, page, crop);
        if (bounds.Width < MinimumSize || bounds.Height < MinimumSize)
        {
            throw new ArgumentException("A crop needs a rectangle.", nameof(crop));
        }

        PdfLibrary.EnsureInitialized();
        using var source = PdfMemDocument.Open(pdf);
        var destination = fpdf_edit.FPDF_CreateNewDocument() ?? throw new InvalidOperationException("PDFium could not create the cropped document.");
        try
        {
            if (fpdf_ppo.FPDF_ImportPages(destination, source.Handle, page.ToString(), 0) == 0)
            {
                throw new InvalidDataException("The PDF page could not be cropped.");
            }

            var imported = fpdfview.FPDF_LoadPage(destination, 0) ?? throw new InvalidOperationException("PDFium could not open the cropped page.");
            try
            {
                var left = (float)bounds.X;
                var bottom = (float)bounds.Y;
                var right = (float)(bounds.X + bounds.Width);
                var top = (float)(bounds.Y + bounds.Height);
                fpdf_transformpage.FPDFPageSetMediaBox(imported, left, bottom, right, top);
                fpdf_transformpage.FPDFPageSetCropBox(imported, left, bottom, right, top);
                Clip(imported, left, bottom, right, top);
                if (fpdf_edit.FPDFPageGenerateContent(imported) == 0)
                {
                    throw new InvalidOperationException("PDFium could not write the cropped content.");
                }
            }
            finally
            {
                fpdfview.FPDF_ClosePage(imported);
            }

            return PdfFileWriter.SaveCopy(destination, "PDFium could not save the cropped page.");
        }
        finally
        {
            fpdfview.FPDF_CloseDocument(destination);
        }
    }

    private static Rect ToPdf(byte[] pdf, int page, Rect crop)
    {
        using var document = PdfDocument.Load(new MemoryStream(pdf), leaveOpen: false);
        var pdfPage = document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        var media = pdfPage.GetMediaBox();
        var left = media.X1 + PdfUnits.ToPoints(crop.Left);
        var right = media.X1 + PdfUnits.ToPoints(crop.Right);
        var top = media.Y2 - PdfUnits.ToPoints(crop.Top);
        var bottom = media.Y2 - PdfUnits.ToPoints(crop.Bottom);
        return new Rect(new Point(left, bottom), new Point(right, top));
    }

    private static void Clip(FpdfPageT page, float left, float bottom, float right, float top)
    {
        var clip = fpdf_transformpage.FPDF_CreateClipPath(left, bottom, right, top);
        try
        {
            fpdf_transformpage.FPDFPageInsertClipPath(page, clip);
        }
        finally
        {
            fpdf_transformpage.FPDF_DestroyClipPath(clip);
        }
    }
}
