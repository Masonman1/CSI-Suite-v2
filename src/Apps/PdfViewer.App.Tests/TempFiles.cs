using System.IO;

namespace PdfViewer.App.Tests;

internal static class TempFiles
{
    public static string File(string name) =>
        Path.Combine(Path.GetTempPath(), "csi-pdf-" + Guid.NewGuid().ToString("N"), name);

    public static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
