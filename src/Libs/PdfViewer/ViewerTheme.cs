using System.Windows;
using Common.UI;

namespace PdfViewer;

// Merged by PdfViewer XAML so App.* theme keys resolve without a host dictionary.
internal sealed class ViewerTheme : ResourceDictionary
{
    public ViewerTheme()
    {
        ThemeManager.Apply(this);
    }
}
