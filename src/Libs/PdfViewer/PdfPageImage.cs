namespace PdfViewer;

internal readonly record struct PdfPageImage(int Width, int Height, byte[] Pixels);
