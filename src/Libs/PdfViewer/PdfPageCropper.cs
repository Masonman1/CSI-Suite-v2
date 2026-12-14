using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfPageCropper
{
    // fpdf_save.h FPDF_NO_INCREMENTAL. A full write, not an append of the source.
    private const ulong SaveFull = 2;

    // pageRectangle is page space: top-left, Y down, DIPs at zoom 1.
    public static byte[] Crop(byte[] pdf, int pageNumber, Rect pageRectangle)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (!(pageRectangle.Width > 0) || !(pageRectangle.Height > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(pageRectangle));
        }

        PdfLibrary.EnsureInitialized();
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        FpdfDocumentT? source = null;
        FpdfDocumentT? destination = null;
        FpdfPageT? page = null;
        try
        {
            source = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null);
            if (source is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            var pageCount = fpdfview.FPDF_GetPageCount(source);
            if (pageNumber < 1 || pageNumber > pageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNumber));
            }

            destination = fpdf_edit.FPDF_CreateNewDocument();
            if (destination is null)
            {
                throw new InvalidOperationException("PDFium could not create a document.");
            }

            if (fpdf_ppo.FPDF_ImportPages(destination, source, pageNumber.ToString(), 0) == 0)
            {
                throw new InvalidDataException(
                    $"Page {pageNumber} could not be imported (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            page = fpdfview.FPDF_LoadPage(destination, 0);
            if (page is null)
            {
                throw new InvalidDataException(
                    $"Page {pageNumber} could not be loaded (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            if (fpdf_edit.FPDFPageGetRotation(page) != 0)
            {
                throw new InvalidOperationException("Only unrotated pages can be cropped.");
            }

            var view = ReadViewBox(page);
            var selection = ToPdf(view, pageRectangle);
            if (Misses(selection, view))
            {
                throw new ArgumentOutOfRangeException(nameof(pageRectangle));
            }

            KeepSelection(page, selection);
            if (fpdf_edit.FPDFPageGenerateContent(page) == 0)
            {
                throw new InvalidOperationException("PDFium could not write the cropped page.");
            }

            ClipToSelection(page, selection);
            SetBoxes(page, selection);
            RemoveAnnotations(page);
            return Save(destination);
        }
        finally
        {
            if (page is not null)
            {
                fpdfview.FPDF_ClosePage(page);
            }

            if (destination is not null)
            {
                fpdfview.FPDF_CloseDocument(destination);
            }

            if (source is not null)
            {
                fpdfview.FPDF_CloseDocument(source);
            }

            pin.Free();
        }
    }

    private static PdfRect ReadViewBox(FpdfPageT page)
    {
        float left = 0;
        float bottom = 0;
        float right = 0;
        float top = 0;
        var found = fpdf_transformpage.FPDFPageGetCropBox(page, ref left, ref bottom, ref right, ref top) != 0;
        if (!found)
        {
            found = fpdf_transformpage.FPDFPageGetMediaBox(page, ref left, ref bottom, ref right, ref top) != 0;
        }

        if (!found)
        {
            throw new InvalidDataException("The page has no view box.");
        }

        return new PdfRect(left, bottom, right, top);
    }

    private static PdfRect ToPdf(PdfRect view, Rect pageRectangle)
    {
        var left = view.Left + PdfLibrary.ToPoints(pageRectangle.X);
        var top = view.Top - PdfLibrary.ToPoints(pageRectangle.Y);
        var width = PdfLibrary.ToPoints(pageRectangle.Width);
        var height = PdfLibrary.ToPoints(pageRectangle.Height);
        return new PdfRect(left, top - height, left + width, top);
    }

    private static void KeepSelection(FpdfPageT page, PdfRect selection)
    {
        var count = fpdf_edit.FPDFPageCountObjects(page);
        for (var index = count - 1; index >= 0; index--)
        {
            var obj = fpdf_edit.FPDFPageGetObject(page, index);
            if (obj is null)
            {
                continue;
            }

            float left = 0;
            float bottom = 0;
            float right = 0;
            float top = 0;
            var hasBounds = fpdf_edit.FPDFPageObjGetBounds(obj, ref left, ref bottom, ref right, ref top) != 0;
            if (hasBounds && Misses(new PdfRect(left, bottom, right, top), selection))
            {
                if (fpdf_edit.FPDFPageRemoveObject(page, obj) == 0)
                {
                    throw new InvalidOperationException("PDFium could not remove a page object.");
                }

                fpdf_edit.FPDFPageObjDestroy(obj);
                continue;
            }

            fpdf_edit.FPDFPageObjTransform(obj, 1, 0, 0, 1, -selection.Left, -selection.Bottom);
            fpdf_transformpage.FPDFPageObjTransformClipPath(obj, 1, 0, 0, 1, -selection.Left, -selection.Bottom);
        }
    }

    private static void ClipToSelection(FpdfPageT page, PdfRect selection)
    {
        using var matrix = new FS_MATRIX_ { A = 1, D = 1 };
        using var clip = new FS_RECTF_
        {
            Left = 0,
            Bottom = 0,
            Right = (float)selection.Width,
            Top = (float)selection.Height
        };
        if (fpdf_transformpage.FPDFPageTransFormWithClip(page, matrix, clip) == 0)
        {
            throw new InvalidOperationException("PDFium could not clip the cropped page.");
        }
    }

    private static void SetBoxes(FpdfPageT page, PdfRect selection)
    {
        var right = (float)selection.Width;
        var top = (float)selection.Height;
        fpdf_transformpage.FPDFPageSetMediaBox(page, 0, 0, right, top);
        fpdf_transformpage.FPDFPageSetCropBox(page, 0, 0, right, top);
        Fit(page, right, top, fpdf_transformpage.FPDFPageGetBleedBox, fpdf_transformpage.FPDFPageSetBleedBox);
        Fit(page, right, top, fpdf_transformpage.FPDFPageGetTrimBox, fpdf_transformpage.FPDFPageSetTrimBox);
        Fit(page, right, top, fpdf_transformpage.FPDFPageGetArtBox, fpdf_transformpage.FPDFPageSetArtBox);
    }

    private static void Fit(
        FpdfPageT page,
        float right,
        float top,
        BoxReader read,
        BoxWriter write)
    {
        float left = 0;
        float bottom = 0;
        float currentRight = 0;
        float currentTop = 0;
        if (read(page, ref left, ref bottom, ref currentRight, ref currentTop) != 0)
        {
            write(page, 0, 0, right, top);
        }
    }

    private static void RemoveAnnotations(FpdfPageT page)
    {
        while (fpdf_annot.FPDFPageGetAnnotCount(page) > 0)
        {
            if (fpdf_annot.FPDFPageRemoveAnnot(page, 0) == 0)
            {
                throw new InvalidOperationException("PDFium could not remove an annotation.");
            }
        }
    }

    private static byte[] Save(FpdfDocumentT document)
    {
        using var stream = new MemoryStream();
        using var writer = new FPDF_FILEWRITE_ { Version = 1 };
        writer.WriteBlock = (_, data, size) =>
        {
            if (data == IntPtr.Zero || size == 0)
            {
                return 1;
            }

            if (size > int.MaxValue)
            {
                return 0;
            }

            var count = (int)size;
            var buffer = new byte[count];
            Marshal.Copy(data, buffer, 0, count);
            stream.Write(buffer, 0, count);
            return 1;
        };

        if (fpdf_save.FPDF_SaveAsCopy(document, writer, SaveFull) == 0)
        {
            throw new InvalidOperationException("PDFium could not save the cropped page.");
        }

        return stream.ToArray();
    }

    private static bool Misses(PdfRect rect, PdfRect other)
    {
        return rect.Right <= other.Left
            || rect.Left >= other.Right
            || rect.Top <= other.Bottom
            || rect.Bottom >= other.Top;
    }

    private readonly record struct PdfRect(double Left, double Bottom, double Right, double Top)
    {
        public double Width => Right - Left;

        public double Height => Top - Bottom;
    }

    private delegate int BoxReader(
        FpdfPageT page,
        ref float left,
        ref float bottom,
        ref float right,
        ref float top);

    private delegate void BoxWriter(FpdfPageT page, float left, float bottom, float right, float top);
}
