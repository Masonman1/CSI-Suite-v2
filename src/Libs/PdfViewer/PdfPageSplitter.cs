using System.IO;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfPageSplitter
{
    private const int MaxFileNameLength = 255;

    public static IReadOnlyList<string> Split(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("PDF file was not found.", path);
        }

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException("Path is required.", nameof(path));
        var folder = Path.Combine(directory, Path.GetFileNameWithoutExtension(fullPath));
        Directory.CreateDirectory(folder);

        using var source = PdfMemDocument.Open(File.ReadAllBytes(fullPath));
        var pageCount = fpdfview.FPDF_GetPageCount(source.Handle);
        if (pageCount == 0)
        {
            return Array.Empty<string>();
        }

        var bookmarks = PdfOutline.Read(source.Handle);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var written = new string[pageCount];
        for (var page = 1; page <= pageCount; page++)
        {
            var fileName = UniqueName(StemFor(source.Handle, bookmarks, page), used);
            var output = Path.Combine(folder, fileName);
            File.WriteAllBytes(output, PdfPageExtractor.Extract(source.Handle, new[] { page }));
            written[page - 1] = output;
        }

        return written;
    }

    private static string StemFor(FpdfDocumentT document, IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        var stem = FirstStem(bookmarks, page);
        if (stem is not null)
        {
            return stem;
        }

        stem = PdfFileName.Sanitize(PdfText.Read((buffer, length) => fpdf_doc.FPDF_GetPageLabel(document, page - 1, buffer, length)));
        return stem.Length > 0 ? stem : $"Page {page}";
    }

    private static string? FirstStem(IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Page == page)
            {
                var stem = PdfFileName.Sanitize(bookmark.Title);
                if (stem.Length > 0)
                {
                    return stem;
                }
            }

            var nested = FirstStem(bookmark.Children, page);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static string UniqueName(string stem, HashSet<string> used)
    {
        var fileName = FileName(stem, null);
        if (used.Add(fileName))
        {
            return fileName;
        }

        for (var number = 2; ; number++)
        {
            fileName = FileName(stem, number);
            if (used.Add(fileName))
            {
                return fileName;
            }
        }
    }

    private static string FileName(string stem, int? number)
    {
        var suffix = number is int value ? $" ({value}).pdf" : ".pdf";
        var maxStem = MaxFileNameLength - suffix.Length;
        if (stem.Length > maxStem)
        {
            stem = stem[..Math.Max(1, maxStem)].TrimEnd(' ', '.');
        }

        if (stem.Length == 0)
        {
            stem = "Page";
        }

        return stem + suffix;
    }
}
