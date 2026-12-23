using System.Windows;

namespace PdfViewer;

internal readonly record struct PageClip(int Page, Rect Bounds);
