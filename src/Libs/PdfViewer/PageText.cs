using System.Windows;
using PDFiumCore;

namespace PdfViewer;

internal static class PageText
{
    public static IReadOnlyList<PageChar> Chars(byte[] document, int page, int pageCount)
    {
        ArgumentNullException.ThrowIfNull(document);
        var chars = new List<PageChar>();
        if (page < 1 || pageCount < 1)
        {
            return chars;
        }

        using var pdf = PdfMemDocument.Open(document);
        var pdfPage = fpdfview.FPDF_LoadPage(pdf.Handle, page - 1);
        if (pdfPage is null)
        {
            return chars;
        }

        try
        {
            var height = fpdfview.FPDF_GetPageHeightF(pdfPage);
            var textPage = fpdf_text.FPDFTextLoadPage(pdfPage);
            if (textPage is null)
            {
                return chars;
            }

            try
            {
                var count = fpdf_text.FPDFTextCountChars(textPage);
                for (var index = 0; index < count; index++)
                {
                    double left = 0;
                    double right = 0;
                    double bottom = 0;
                    double top = 0;
                    if (fpdf_text.FPDFTextGetCharBox(textPage, index, ref left, ref right, ref bottom, ref top) == 0)
                    {
                        continue;
                    }

                    var unicode = fpdf_text.FPDFTextGetUnicode(textPage, index);
                    if (unicode == 0 || unicode > char.MaxValue)
                    {
                        continue;
                    }

                    var bounds = ToPageDip(left, right, bottom, top, height);
                    if (bounds.IsEmpty)
                    {
                        continue;
                    }

                    chars.Add(new PageChar(bounds, (char)unicode));
                }
            }
            finally
            {
                fpdf_text.FPDFTextClosePage(textPage);
            }
        }
        finally
        {
            fpdfview.FPDF_ClosePage(pdfPage);
        }

        return chars;
    }

    public static void Copy(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Clipboard.SetText(text);
    }

    private static Rect ToPageDip(double left, double right, double bottom, double top, float pageHeight)
    {
        var x = PdfUnits.ToDips(Math.Min(left, right));
        var y = PdfUnits.ToDips(pageHeight - Math.Max(bottom, top));
        var width = PdfUnits.ToDips(Math.Abs(right - left));
        var height = PdfUnits.ToDips(Math.Abs(top - bottom));
        return new Rect(x, y, width, height);
    }

    internal readonly record struct PageChar(Rect Bounds, char Value);
}
