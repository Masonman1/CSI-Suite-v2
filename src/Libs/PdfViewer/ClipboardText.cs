using System.Windows;

namespace PdfViewer;

internal static class ClipboardText
{
    public static void Copy(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Clipboard.SetText(text);
    }
}
