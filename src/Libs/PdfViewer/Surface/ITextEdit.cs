using System.Windows.Media;

namespace PdfViewer;

internal interface ITextEdit : IMarkup
{
    double FontSize { get; }

    Color Color { get; }

    TextPlacement Placement();

    void Apply(double fontSize, Color color);

    void BeginEdit();

    void Commit(string text);

    void Cancel();
}
