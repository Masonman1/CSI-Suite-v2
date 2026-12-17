using System.Runtime.CompilerServices;
using Common.UI.Tests;

namespace PdfViewer.Tests;

internal static class PackSetup
{
    [ModuleInitializer]
    internal static void Init()
    {
        ThemeManagerTests.EnsurePack();
    }
}
