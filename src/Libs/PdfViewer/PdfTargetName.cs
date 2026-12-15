using System.IO;

namespace PdfViewer;

public static class PdfTargetName
{
    private const string DefaultSaveName = "document.pdf";
    private const string DefaultExtractName = "extract.pdf";

    public static string Save(string? currentPath) => FileNameOrDefault(currentPath, DefaultSaveName);

    public static string Extract(string? currentPath)
    {
        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return DefaultExtractName;
        }

        var name = Path.GetFileNameWithoutExtension(currentPath);
        return name.Length == 0 ? DefaultExtractName : name + " extract.pdf";
    }

    private static string FileNameOrDefault(string? currentPath, string fallback)
    {
        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return fallback;
        }

        var name = Path.GetFileName(currentPath);
        return name.Length == 0 ? fallback : name;
    }
}
