using System.Windows;

namespace PdfViewer;

internal readonly record struct PageFragment(
    string Text,
    Rect Bounds,
    Rect LineBox,
    string FontName,
    double FontSize);
