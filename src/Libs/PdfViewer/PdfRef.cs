namespace PdfViewer;

internal sealed class PdfRef : PdfValue
{
    public PdfRef(int number, int generation)
    {
        Number = number;
        Generation = generation;
    }

    public int Number { get; }

    public int Generation { get; }
}
