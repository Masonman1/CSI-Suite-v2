using System.Windows.Input;

namespace PdfViewer;

internal static class HighlightCursor
{
    private const int HotX = 2;
    private const int HotY = 30;

    internal static Cursor Marker { get; } = CursorFile.FromImage("/PdfViewer;component/Assets/highlighter-cursor.png", HotX, HotY);

    internal static Cursor Choose(bool nearText)
    {
        return nearText ? ToolCursor.Text : Marker;
    }

    internal static Cursor Drag(bool freeLine)
    {
        return freeLine ? Marker : ToolCursor.Text;
    }
}
