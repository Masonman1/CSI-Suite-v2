namespace PdfViewer.Surface;

internal static class ThumbnailReflow
{
    internal const int MinColumns = 1;

    internal static int Columns(double availableWidth, double slotWidth, int maxColumns)
    {
        if (!double.IsFinite(slotWidth) || slotWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slotWidth));
        }

        if (maxColumns < MinColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(maxColumns));
        }

        if (!double.IsFinite(availableWidth) || availableWidth < slotWidth)
        {
            return MinColumns;
        }

        var columns = (int)Math.Floor(availableWidth / slotWidth);
        if (columns < MinColumns)
        {
            return MinColumns;
        }

        if (columns > maxColumns)
        {
            return maxColumns;
        }

        return columns;
    }
}
