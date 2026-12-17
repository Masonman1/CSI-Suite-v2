using System.Windows.Input;

namespace PdfViewer;

internal static class TypewriterCursor
{
    internal const int HotX = 14;
    internal const int HotY = 25;

    internal static Cursor Beam { get; } = CursorFile.FromImage("/PdfViewer;component/Assets/typewriter-cursor.png", HotX, HotY);
}
