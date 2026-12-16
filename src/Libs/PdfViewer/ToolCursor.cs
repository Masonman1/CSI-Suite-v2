using System.Windows.Input;

namespace PdfViewer;

internal static class ToolCursor
{
    public static Cursor Pan { get; } = Cursors.Hand;

    public static Cursor Text { get; } = Cursors.IBeam;

    public static Cursor Continuous { get; } = Cursors.Hand;

    public static Cursor? Resolve(PagePane pane, bool active, Cursor? toolCursor)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (active && toolCursor is not null)
        {
            return toolCursor;
        }

        return pane.Continuous ? Continuous : null;
    }
}
