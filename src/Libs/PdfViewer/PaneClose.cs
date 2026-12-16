namespace PdfViewer;

internal static class PaneClose
{
    public static void Primary(Func<bool> split, Action promote, Action unsplit)
    {
        ArgumentNullException.ThrowIfNull(split);
        ArgumentNullException.ThrowIfNull(promote);
        ArgumentNullException.ThrowIfNull(unsplit);
        if (split())
        {
            promote();
        }

        unsplit();
    }

    public static void Secondary(Action unsplit)
    {
        ArgumentNullException.ThrowIfNull(unsplit);
        unsplit();
    }
}
