using System.Windows;

namespace PdfViewer;

internal readonly record struct TextHit(string Text, IReadOnlyList<Rect> Bands);
