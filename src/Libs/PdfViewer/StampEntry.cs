namespace PdfViewer;

public sealed class StampEntry
{
    internal StampEntry(string id, string name, byte[] pdf)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(pdf);
        Id = id;
        Name = name;
        Pdf = pdf;
    }

    public string Id { get; }

    public string Name { get; }

    public byte[] Pdf { get; }
}
