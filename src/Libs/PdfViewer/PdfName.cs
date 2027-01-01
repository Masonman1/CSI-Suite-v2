namespace PdfViewer;

internal sealed class PdfName : PdfValue
{
    public PdfName(string text)
    {
        Text = text;
    }

    public string Text { get; }
}
