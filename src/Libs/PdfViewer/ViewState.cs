namespace PdfViewer;

internal readonly record struct ViewState(int Page, double Zoom, double HorizontalOffset, double VerticalOffset);
