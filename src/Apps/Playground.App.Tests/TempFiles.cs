using System.IO;

namespace Playground.App.Tests;

internal static class TempFiles
{
    public static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-vm-" + Guid.NewGuid().ToString("N"), "ui.json");

    public static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
