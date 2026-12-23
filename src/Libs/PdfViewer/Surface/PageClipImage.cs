using System.Windows;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal readonly record struct PageClipImage(int Page, BitmapSource Image, Rect Clip);
