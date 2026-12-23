using System.Windows;

namespace PdfViewer.Surface;

internal static class ThumbnailInsert
{
    internal static int Index(ThumbnailLayout layout, Point pointer)
    {
        if (layout.Count <= 0 || layout.Columns < ThumbnailReflow.MinColumns)
        {
            return 0;
        }

        var strideX = layout.SlotWidth + layout.Gap;
        var strideY = layout.SlotHeight + layout.Gap;
        if (strideX <= 0 || strideY <= 0)
        {
            return 0;
        }

        var contentX = pointer.X - layout.OriginX + layout.HorizontalOffset;
        var contentY = pointer.Y + layout.VerticalOffset;
        var rows = (layout.Count + layout.Columns - 1) / layout.Columns;
        if (contentY < 0)
        {
            return 0;
        }

        var row = (int)Math.Floor(contentY / strideY);
        if (row >= rows)
        {
            return layout.Count;
        }

        if (row < 0)
        {
            row = 0;
        }

        var localY = contentY - (row * strideY);
        if (localY > layout.SlotHeight && row < rows - 1)
        {
            var nextRowStart = (row + 1) * layout.Columns;
            if (contentX < layout.SlotWidth / 2)
            {
                return nextRowStart > layout.Count ? layout.Count : nextRowStart;
            }

            var rowEnd = Math.Min(layout.Count, (row + 1) * layout.Columns);
            return rowEnd;
        }

        if (contentX < 0)
        {
            return row * layout.Columns;
        }

        var column = (int)Math.Floor(contentX / strideX);
        if (column < 0)
        {
            column = 0;
        }

        if (column >= layout.Columns)
        {
            var rowEnd = Math.Min(layout.Count, (row + 1) * layout.Columns);
            return rowEnd;
        }

        var index = (row * layout.Columns) + column;
        if (index >= layout.Count)
        {
            return layout.Count;
        }

        var localX = contentX - (column * strideX);
        if (localX > layout.SlotWidth / 2)
        {
            return index + 1;
        }

        return index;
    }

    internal static Rect Slot(ThumbnailLayout layout, int index)
    {
        if (index < 0 || index >= layout.Count || layout.Columns < ThumbnailReflow.MinColumns)
        {
            return Rect.Empty;
        }

        var row = index / layout.Columns;
        var column = index % layout.Columns;
        var x = layout.OriginX + (column * (layout.SlotWidth + layout.Gap)) - layout.HorizontalOffset;
        var y = (row * (layout.SlotHeight + layout.Gap)) - layout.VerticalOffset;
        return new Rect(x, y, layout.SlotWidth, layout.SlotHeight);
    }

    internal static Rect Bar(ThumbnailLayout layout, int insertionIndex, double thickness)
    {
        if (layout.Count <= 0 || !double.IsFinite(thickness) || thickness <= 0)
        {
            return Rect.Empty;
        }

        if (insertionIndex < 0)
        {
            insertionIndex = 0;
        }

        if (insertionIndex > layout.Count)
        {
            insertionIndex = layout.Count;
        }

        if (insertionIndex == 0)
        {
            return VerticalBar(Slot(layout, 0), layout.Gap, thickness, before: true);
        }

        if (insertionIndex == layout.Count)
        {
            return VerticalBar(Slot(layout, layout.Count - 1), layout.Gap, thickness, before: false);
        }

        if (layout.Columns > ThumbnailReflow.MinColumns && insertionIndex % layout.Columns == 0)
        {
            var slot = Slot(layout, insertionIndex);
            var width = ContentWidth(layout);
            var y = slot.Top - (layout.Gap / 2) - (thickness / 2);
            return new Rect(layout.OriginX - layout.HorizontalOffset, y, width, thickness);
        }

        return VerticalBar(Slot(layout, insertionIndex), layout.Gap, thickness, before: true);
    }

    private static Rect VerticalBar(Rect slot, double gap, double thickness, bool before)
    {
        if (slot.IsEmpty)
        {
            return Rect.Empty;
        }

        var x = before
            ? slot.Left - (gap / 2) - (thickness / 2)
            : slot.Right + (gap / 2) - (thickness / 2);
        return new Rect(x, slot.Top, thickness, slot.Height);
    }

    private static double ContentWidth(ThumbnailLayout layout)
    {
        if (layout.Columns <= 0)
        {
            return 0;
        }

        return (layout.Columns * layout.SlotWidth) + ((layout.Columns - 1) * layout.Gap);
    }
}
