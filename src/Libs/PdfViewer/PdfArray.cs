namespace PdfViewer;

internal sealed class PdfArray : PdfValue
{
    public List<PdfValue> Items { get; } = new();
}
