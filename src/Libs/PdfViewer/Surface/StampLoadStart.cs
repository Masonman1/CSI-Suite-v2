namespace PdfViewer;

internal readonly record struct StampLoadStart(
    int Load,
    SurfaceToolKind Kind,
    DocumentSession? Session,
    Task Switching);
