namespace PdfViewer.Surface;

internal readonly record struct ThumbnailLayout(
    int Columns,
    int Count,
    double SlotWidth,
    double SlotHeight,
    double Gap,
    double OriginX,
    double HorizontalOffset,
    double VerticalOffset);
