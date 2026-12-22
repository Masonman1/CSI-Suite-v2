using System.Windows;

namespace PdfViewer;

internal readonly record struct PageViewState(int Page, double Scale, Point Center);
