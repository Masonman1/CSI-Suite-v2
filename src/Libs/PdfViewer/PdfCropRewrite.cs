using System.IO;
using System.Windows;
using PdfLibrary.Document;
using PdfLibrary.Structure;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfCropRewrite
{
    internal const int MinimumVertices = 3;
    internal const double MinimumSize = 1;

    private const int FirstPage = 1;

    public static byte[] Rewrite(byte[] pdf, int page, IReadOnlyList<Point> crop)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(crop);
        if (page < FirstPage)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (crop.Count < MinimumVertices)
        {
            throw new ArgumentException("A crop needs a closed shape.", nameof(crop));
        }

        var polygon = ToPdf(pdf, page, crop);
        var bounds = Bounds(polygon);
        if (bounds.Width < MinimumSize || bounds.Height < MinimumSize)
        {
            throw new ArgumentException("A crop needs a closed shape.", nameof(crop));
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
                KeepIntersecting(imported, polygon, bounds);
                Translate(imported, -bounds.X, -bounds.Y);
                rewritten = fpdf_edit.FPDFPageNew(destination, 1, bounds.Width, bounds.Height)
                    ?? throw new InvalidOperationException("PDFium could not create the cropped page.");
                MoveObjects(imported, rewritten);
                Clip(rewritten, bounds);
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

    private static Point[] ToPdf(byte[] pdf, int page, IReadOnlyList<Point> crop)
    {
        using var document = PdfDocument.Load(new MemoryStream(pdf), leaveOpen: false);
        var pdfPage = document.GetPage(page - 1) ?? throw new InvalidOperationException(PdfPageRenderer.NoDocument);
        var media = pdfPage.GetMediaBox();
        var polygon = new Point[crop.Count];
        for (var index = 0; index < crop.Count; index++)
        {
            var point = crop[index];
            polygon[index] = new Point(
                media.X1 + PdfUnits.ToPoints(point.X),
                media.Y2 - PdfUnits.ToPoints(point.Y));
        }

        return polygon;
    }

    private static void KeepIntersecting(FpdfPageT page, Point[] polygon, Rect bounds)
    {
        for (var index = fpdf_edit.FPDFPageCountObjects(page) - 1; index >= 0; index--)
        {
            var item = fpdf_edit.FPDFPageGetObject(page, index);
            if (item is null)
            {
                continue;
            }

            if (Intersects(item, polygon, bounds))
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

    private static bool Intersects(FpdfPageobjectT item, Point[] polygon, Rect bounds)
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
        if (!box.IntersectsWith(bounds))
        {
            return false;
        }

        if (IsRectangle(polygon))
        {
            return true;
        }

        return Overlaps(box, polygon);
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

    private static bool Overlaps(Rect box, Point[] polygon)
    {
        if (Contains(polygon, box.TopLeft)
            || Contains(polygon, box.TopRight)
            || Contains(polygon, box.BottomLeft)
            || Contains(polygon, box.BottomRight))
        {
            return true;
        }

        foreach (var vertex in polygon)
        {
            if (box.Contains(vertex))
            {
                return true;
            }
        }

        var edges = new[]
        {
            (box.TopLeft, box.TopRight),
            (box.TopRight, box.BottomRight),
            (box.BottomRight, box.BottomLeft),
            (box.BottomLeft, box.TopLeft)
        };
        for (var index = 0; index < polygon.Length; index++)
        {
            var start = polygon[index];
            var end = polygon[(index + 1) % polygon.Length];
            foreach (var edge in edges)
            {
                if (Crosses(start, end, edge.Item1, edge.Item2))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Contains(Point[] polygon, Point point)
    {
        var inside = false;
        for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
        {
            var current = polygon[index];
            var prior = polygon[previous];
            var straddles = (current.Y > point.Y) != (prior.Y > point.Y);
            if (!straddles)
            {
                continue;
            }

            var at = ((prior.X - current.X) * (point.Y - current.Y) / (prior.Y - current.Y)) + current.X;
            if (point.X < at)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    private static bool Crosses(Point a1, Point a2, Point b1, Point b2)
    {
        var d1 = Direction(a1, a2, b1);
        var d2 = Direction(a1, a2, b2);
        var d3 = Direction(b1, b2, a1);
        var d4 = Direction(b1, b2, a2);
        return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0))
            && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
    }

    private static double Direction(Point start, Point end, Point point)
    {
        return ((point.X - start.X) * (end.Y - start.Y)) - ((point.Y - start.Y) * (end.X - start.X));
    }

    private static bool IsRectangle(Point[] polygon)
    {
        if (polygon.Length != 4)
        {
            return false;
        }

        var bounds = Bounds(polygon);
        foreach (var point in polygon)
        {
            var onVertical = point.X == bounds.Left || point.X == bounds.Right;
            var onHorizontal = point.Y == bounds.Top || point.Y == bounds.Bottom;
            if (!onVertical || !onHorizontal)
            {
                return false;
            }
        }

        return true;
    }

    private static Rect Bounds(Point[] polygon)
    {
        var left = polygon[0].X;
        var right = polygon[0].X;
        var bottom = polygon[0].Y;
        var top = polygon[0].Y;
        for (var index = 1; index < polygon.Length; index++)
        {
            left = Math.Min(left, polygon[index].X);
            right = Math.Max(right, polygon[index].X);
            bottom = Math.Min(bottom, polygon[index].Y);
            top = Math.Max(top, polygon[index].Y);
        }

        return new Rect(new Point(left, bottom), new Point(right, top));
    }
}
