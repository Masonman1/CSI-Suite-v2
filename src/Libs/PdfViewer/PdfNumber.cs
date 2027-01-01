namespace PdfViewer;

internal sealed class PdfNumber : PdfValue
{
    public PdfNumber(string raw)
    {
        Raw = raw;
    }

    public string Raw { get; }
}
