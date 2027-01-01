using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal readonly record struct TextPlacement(
    string Text,
    string FontFamily,
    double FontSize,
    Color Color,
    bool Bold,
    bool Italic,
    bool Underline,
    HorizontalAlignment HorizontalAlignment,
    VerticalAlignment VerticalAlignment,
    Rect Bounds);
