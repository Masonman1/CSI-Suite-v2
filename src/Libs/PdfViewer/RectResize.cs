using System.Windows;

namespace PdfViewer;

internal static class RectResize
{
    internal enum Edge
    {
        North,
        NorthEast,
        East,
        SouthEast,
        South,
        SouthWest,
        West,
        NorthWest
    }

    internal static Rect Apply(Rect origin, Edge edge, Point pagePoint, Size pageSize, double minimumSize)
    {
        var left = origin.Left;
        var top = origin.Top;
        var right = origin.Right;
        var bottom = origin.Bottom;

        if (edge is Edge.West or Edge.NorthWest or Edge.SouthWest)
        {
            left = PagePoint.Clamp(pagePoint.X, 0, right - minimumSize);
        }

        if (edge is Edge.East or Edge.NorthEast or Edge.SouthEast)
        {
            right = PagePoint.Clamp(pagePoint.X, left + minimumSize, pageSize.Width);
        }

        if (edge is Edge.North or Edge.NorthWest or Edge.NorthEast)
        {
            top = PagePoint.Clamp(pagePoint.Y, 0, bottom - minimumSize);
        }

        if (edge is Edge.South or Edge.SouthWest or Edge.SouthEast)
        {
            bottom = PagePoint.Clamp(pagePoint.Y, top + minimumSize, pageSize.Height);
        }

        return new Rect(new Point(left, top), new Point(right, bottom));
    }

    internal static Edge ToEdge(MarkupHandle handle)
    {
        return handle switch
        {
            MarkupHandle.North => Edge.North,
            MarkupHandle.NorthEast => Edge.NorthEast,
            MarkupHandle.East => Edge.East,
            MarkupHandle.SouthEast => Edge.SouthEast,
            MarkupHandle.South => Edge.South,
            MarkupHandle.SouthWest => Edge.SouthWest,
            MarkupHandle.West => Edge.West,
            MarkupHandle.NorthWest => Edge.NorthWest,
            _ => throw new ArgumentOutOfRangeException(nameof(handle)),
        };
    }
}
