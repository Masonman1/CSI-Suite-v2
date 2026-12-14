using System.IO;
using System.Runtime.InteropServices;
using PDFiumCore;

namespace PdfViewer;

internal static class PdfPageSplitter
{
    private const int MaxFileNameLength = 255;

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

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

        PdfLibrary.EnsureInitialized();
        var bytes = File.ReadAllBytes(fullPath);
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        FpdfDocumentT? source = null;
        try
        {
            source = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), bytes.Length, null);
            if (source is null)
            {
                throw new InvalidDataException(
                    $"The file is not a readable PDF (PDFium error {fpdfview.FPDF_GetLastError()}).");
            }

            var pageCount = fpdfview.FPDF_GetPageCount(source);
            if (pageCount == 0)
            {
                return Array.Empty<string>();
            }

            var bookmarks = PdfOutline.Read(source);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var written = new string[pageCount];
            for (var page = 1; page <= pageCount; page++)
            {
                var fileName = UniqueName(StemFor(source, bookmarks, page), used);
                var output = Path.Combine(folder, fileName);
                File.WriteAllBytes(output, Extract(source, page));
                written[page - 1] = output;
            }

            return written;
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

    private static string StemFor(FpdfDocumentT document, IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        var stem = FirstStem(bookmarks, page);
        if (stem is not null)
        {
            return stem;
        }

        stem = Sanitize(PdfText.Read((buffer, length) => fpdf_doc.FPDF_GetPageLabel(document, page - 1, buffer, length)));
        return stem.Length > 0 ? stem : $"Page {page}";
    }

    private static string? FirstStem(IReadOnlyList<PdfBookmark> bookmarks, int page)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Page == page)
            {
                var stem = Sanitize(bookmark.Title);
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

    private static byte[] Extract(FpdfDocumentT source, int pageNumber)
    {
        FpdfDocumentT? destination = null;
        try
        {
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

            return PdfFileWriter.SaveCopy(destination, "PDFium could not save the page.");
        }
        finally
        {
            if (destination is not null)
            {
                fpdfview.FPDF_CloseDocument(destination);
            }
        }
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

    private static string Sanitize(string title)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = title.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (Array.IndexOf(invalid, chars[i]) >= 0)
            {
                chars[i] = '_';
            }
        }

        var stem = new string(chars).Trim().TrimEnd('.');
        if (stem.Length == 0)
        {
            return string.Empty;
        }

        var device = stem;
        var dot = stem.IndexOf('.');
        if (dot >= 0)
        {
            device = stem[..dot];
        }

        if (ReservedNames.Contains(device))
        {
            stem += "_";
        }

        return stem;
    }
}
