using System.IO;
using Common.Core;
using PdfViewer;

namespace Playground.App.Tests;

internal static class HostStampLibrary
{
    public static StampLibrary Open(string settingsPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(settingsPath);
        var folder = Path.GetDirectoryName(settingsPath);
        if (string.IsNullOrEmpty(folder))
        {
            throw new InvalidOperationException("Settings path has no directory.");
        }

        return new StampLibrary(StampLibraryPath.In(folder));
    }
}
