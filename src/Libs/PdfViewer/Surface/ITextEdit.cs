using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal interface ITextEdit : IMarkup
{
    double FontSize { get; }

    Color Color { get; }

    TextPlacement Placement();

    void Apply(double fontSize, Color color);

    void ApplyStyle(bool bold, bool italic, bool underline, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment);

    void BeginEdit();

    void Commit(string text);

    void Cancel();
}
