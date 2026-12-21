using System.Windows.Media;

namespace PdfViewer;

internal interface IFilledMarkup
{
    void ApplyFill(Color fill, double fillOpacity);
}
