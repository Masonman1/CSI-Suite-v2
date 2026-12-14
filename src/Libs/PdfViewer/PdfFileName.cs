using System.IO;

namespace PdfViewer;

internal static class PdfFileName
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public static string Sanitize(string title)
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
