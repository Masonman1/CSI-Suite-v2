namespace PdfViewer;

internal sealed class PdfDict : PdfValue
{
    public List<(string Name, PdfValue Value)> Items { get; } = new();

    public PdfValue? Get(string name)
    {
        PdfValue? value = null;
        foreach (var (itemName, item) in Items)
        {
            if (itemName == name)
            {
                value = item;
            }
        }

        return value;
    }
}
