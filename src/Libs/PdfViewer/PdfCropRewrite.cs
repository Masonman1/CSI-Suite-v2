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
            FpdfPageT? rewritten = null;
            try
            {
                KeepIntersecting(imported, bounds);
                Translate(imported, -bounds.X, -bounds.Y);
                rewritten = fpdf_edit.FPDFPageNew(destination, 1, bounds.Width, bounds.Height)
                    ?? throw new InvalidOperationException("PDFium could not create the cropped page.");
                MoveObjects(imported, rewritten);
                fpdf_transformpage.FPDFPageSetMediaBox(rewritten, 0, 0, (float)bounds.Width, (float)bounds.Height);
                fpdf_transformpage.FPDFPageSetCropBox(rewritten, 0, 0, (float)bounds.Width, (float)bounds.Height);
            }
            finally
            {
                fpdfview.FPDF_ClosePage(imported);
            }

            fpdf_edit.FPDFPageDelete(destination, 0);
            try
            {
                if (fpdf_edit.FPDFPageGenerateContent(rewritten) == 0)
                {
                    throw new InvalidOperationException("PDFium could not write the cropped content.");
                }

                Clip(rewritten, bounds);
                if (fpdf_edit.FPDFPageGenerateContent(rewritten) == 0)
                {
                    throw new InvalidOperationException("PDFium could not write the cropped content.");
                }
            }
            finally
            {
                fpdfview.FPDF_ClosePage(rewritten);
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

    private static void KeepIntersecting(FpdfPageT page, Rect bounds)
    {
        for (var index = fpdf_edit.FPDFPageCountObjects(page) - 1; index >= 0; index--)
        {
            var item = fpdf_edit.FPDFPageGetObject(page, index);
            if (item is null)
            {
                continue;
            }

            if (Intersects(item, bounds))
            {
                continue;
            }

            if (fpdf_edit.FPDFPageRemoveObject(page, item) != 0)
            {
                fpdf_edit.FPDFPageObjDestroy(item);
            }
        }
    }

    private static void MoveObjects(FpdfPageT source, FpdfPageT destination)
    {
        var moving = new List<FpdfPageobjectT>();
        var count = fpdf_edit.FPDFPageCountObjects(source);
        for (var index = 0; index < count; index++)
        {
            var item = fpdf_edit.FPDFPageGetObject(source, index);
            if (item is not null)
            {
                moving.Add(item);
            }
        }

        foreach (var item in moving)
        {
            if (fpdf_edit.FPDFPageRemoveObject(source, item) == 0)
            {
                throw new InvalidOperationException("PDFium could not move cropped content.");
            }

            if (fpdf_edit.FPDFPageInsertObject(destination, item) == 0)
            {
                throw new InvalidOperationException("PDFium could not place cropped content.");
            }
        }
    }

    private static bool Intersects(FpdfPageobjectT item, Rect bounds)
    {
        float left = 0;
        float bottom = 0;
        float right = 0;
        float top = 0;
        if (fpdf_edit.FPDFPageObjGetBounds(item, ref left, ref bottom, ref right, ref top) == 0)
        {
            return true;
        }

        var box = new Rect(new Point(left, bottom), new Point(right, top));
        return box.IntersectsWith(bounds);
    }

    private static void Translate(FpdfPageT page, double dx, double dy)
    {
        var count = fpdf_edit.FPDFPageCountObjects(page);
        for (var index = 0; index < count; index++)
        {
            var item = fpdf_edit.FPDFPageGetObject(page, index);
            if (item is null)
            {
                continue;
            }

            fpdf_edit.FPDFPageObjTransform(item, 1, 0, 0, 1, dx, dy);
        }
    }

    private static void Clip(FpdfPageT page, Rect bounds)
    {
        var clip = fpdf_transformpage.FPDF_CreateClipPath(0, 0, (float)bounds.Width, (float)bounds.Height);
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
