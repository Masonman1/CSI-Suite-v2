namespace PdfViewer.Surface;

internal static class ThumbnailReflow
{
    internal const int MinColumns = 1;

    internal static int Columns(double availableWidth, double slotWidth, double gap, int maxColumns)
    {
        if (!double.IsFinite(slotWidth) || slotWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slotWidth));
        }

        if (!double.IsFinite(gap) || gap < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gap));
        }

        if (maxColumns < MinColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(maxColumns));
        }

        if (!double.IsFinite(availableWidth) || availableWidth < slotWidth)
        {
            return MinColumns;
        }

        var stride = slotWidth + gap;
        var columns = (int)Math.Floor((availableWidth + gap) / stride);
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
