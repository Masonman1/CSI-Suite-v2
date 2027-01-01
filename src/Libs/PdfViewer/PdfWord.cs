namespace PdfViewer;

internal sealed class PdfWord : PdfValue
{
    public PdfWord(string text)
    {
        Text = text;
    }

    public string Text { get; }
}
