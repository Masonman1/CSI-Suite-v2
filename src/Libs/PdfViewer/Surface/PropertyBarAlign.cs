using System.Windows;
using System.Windows.Controls;

namespace PdfViewer;

internal static class PropertyBarAlign
{
    internal static HorizontalAlignment? Read(object sender, Button left, Button center, Button right)
    {
        if (sender is not Button clicked)
        {
            return null;
        }

        if (ReferenceEquals(clicked, left))
        {
            return HorizontalAlignment.Left;
        }

        if (ReferenceEquals(clicked, center))
        {
            return HorizontalAlignment.Center;
        }

        if (ReferenceEquals(clicked, right))
        {
            return HorizontalAlignment.Right;
        }

        return null;
    }
}
