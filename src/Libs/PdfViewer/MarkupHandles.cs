namespace PdfViewer;

internal static class MarkupHandles
{
    internal static bool IsBoxHandle(MarkupHandle handle)
    {
        return handle is MarkupHandle.North
            or MarkupHandle.East
            or MarkupHandle.South
            or MarkupHandle.West
            or MarkupHandle.NorthEast
            or MarkupHandle.NorthWest
            or MarkupHandle.SouthEast
            or MarkupHandle.SouthWest;
    }
}
