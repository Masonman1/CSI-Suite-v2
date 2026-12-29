using System.Globalization;
using System.IO;
using System.Text;

namespace PdfViewer.Surface;

internal static class SplitDocumentName
{
    private const int FirstSuffix = 2;

    public static string FileName(string? label, string? bookmark, int visualPage, ISet<string> used)
    {
        ArgumentNullException.ThrowIfNull(used);
        if (visualPage < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(visualPage));
        }

        var stem = Stem(label, bookmark, visualPage);
        var unique = Unique(stem, used);
        used.Add(unique);
        return unique + ".pdf";
    }

    private static string Stem(string? label, string? bookmark, int visualPage)
    {
        if (TryStem(label, out var fromLabel))
        {
            return fromLabel;
        }

        if (TryStem(bookmark, out var fromBookmark))
        {
            return fromBookmark;
        }

        return "Page " + visualPage.ToString(CultureInfo.InvariantCulture);
    }

    private static bool TryStem(string? value, out string stem)
    {
        stem = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var sanitized = Sanitize(value);
        if (sanitized.Length == 0)
        {
            return false;
        }

        stem = sanitized;
        return true;
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var text = new StringBuilder(value.Length);
        foreach (var character in value.Trim())
        {
            text.Append(Array.IndexOf(invalid, character) >= 0 ? '_' : character);
        }

        return text.ToString().Trim().TrimEnd('.');
    }

    private static string Unique(string stem, ISet<string> used)
    {
        if (!used.Contains(stem))
        {
            return stem;
        }

        var suffix = FirstSuffix;
        while (true)
        {
            var candidate = stem + " (" + suffix.ToString(CultureInfo.InvariantCulture) + ")";
            if (!used.Contains(candidate))
            {
                return candidate;
            }

            suffix++;
        }
    }
}
