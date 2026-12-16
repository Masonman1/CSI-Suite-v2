namespace PdfViewer;

internal static class ContinuousPane
{
    public static void Toggle(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Continuous = !pane.Continuous;
    }

    public static void Disable(PagePane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        pane.Continuous = false;
    }

    public static void Copy(PagePane source, PagePane target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        target.Continuous = source.Continuous;
    }
}
