using System.Windows.Input;

namespace PdfViewer;

internal static class ToolCursor
{
    public static Cursor? Resolve(PagePane pane, bool active, Cursor? toolCursor)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (active && toolCursor is not null)
        {
            return toolCursor;
        }

        return pane.Continuous ? Cursors.Hand : null;
    }
}
