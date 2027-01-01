namespace PdfViewer;

internal sealed class PdfRaw : PdfValue
{
    public PdfRaw(string text)
    {
        Text = text;
    }

    public string Text { get; }
}
