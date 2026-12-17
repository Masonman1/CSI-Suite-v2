using System.IO;
using System.Text.Json;
using PDFiumCore;

namespace PdfViewer;

public sealed class StampLibrary
{
    private const int IdLength = 32;
    private readonly string _directory;

    public StampLibrary(string directory)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        _directory = directory;
    }

    public IReadOnlyList<StampEntry> Load()
    {
        try
        {
            return Read();
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(ex.Message, ex);
        }
    }

    public StampEntry Add(string name, byte[] file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var pdf = Normalize(file);
        List<CatalogItem> items;
        try
        {
            items = ReadCatalog();
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(ex.Message, ex);
        }

        var id = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(_directory);
        File.WriteAllBytes(Path.Combine(_directory, id + ".pdf"), pdf);
        items.Add(new CatalogItem { Id = id, Name = name.Trim() });
        WriteCatalog(items);
        return new StampEntry(id, name.Trim(), pdf);
    }

    private IReadOnlyList<StampEntry> Read()
    {
        var items = ReadCatalog();
        var entries = new List<StampEntry>(items.Count);
        foreach (var item in items)
        {
            if (item.Id is not string id || !IsId(id) || string.IsNullOrWhiteSpace(item.Name))
            {
                throw new InvalidDataException("Stamp library entry is incomplete.");
            }

            var pdf = File.ReadAllBytes(Path.Combine(_directory, id + ".pdf"));
            entries.Add(new StampEntry(id, item.Name, pdf));
        }

        return entries;
    }

    private List<CatalogItem> ReadCatalog()
    {
        var path = CatalogPath();
        if (!File.Exists(path))
        {
            return [];
        }

        var json = File.ReadAllText(path);
        if (json.Length == 0)
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<CatalogItem>>(json) ?? [];
    }

    private void WriteCatalog(List<CatalogItem> items)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(CatalogPath(), JsonSerializer.Serialize(items));
    }

    private string CatalogPath()
    {
        return Path.Combine(_directory, "catalog.json");
    }

    private static byte[] Normalize(byte[] file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (IsPng(file))
        {
            var pdf = StampPdf.FromPng(file);
            RequirePages(pdf);
            return pdf;
        }

        if (IsPdf(file))
        {
            RequirePages(file);
            return file;
        }

        throw new InvalidDataException("A stamp is a PNG or a PDF.");
    }

    private static void RequirePages(byte[] pdf)
    {
        using var document = PdfMemDocument.Open(pdf);
        if (fpdfview.FPDF_GetPageCount(document.Handle) < 1)
        {
            throw new InvalidDataException("Stamp PDF has no page.");
        }
    }

    private static bool IsPng(byte[] file)
    {
        return file.Length >= 8
            && file[0] == 0x89
            && file[1] == 0x50
            && file[2] == 0x4E
            && file[3] == 0x47
            && file[4] == 0x0D
            && file[5] == 0x0A
            && file[6] == 0x1A
            && file[7] == 0x0A;
    }

    private static bool IsPdf(byte[] file)
    {
        return file.Length >= 5
            && file[0] == (byte)'%'
            && file[1] == (byte)'P'
            && file[2] == (byte)'D'
            && file[3] == (byte)'F';
    }

    private static bool IsId(string? id)
    {
        if (id is null || id.Length != IdLength)
        {
            return false;
        }

        foreach (var character in id)
        {
            var hex = character is >= '0' and <= '9' or >= 'a' and <= 'f';
            if (!hex)
            {
                return false;
            }
        }

        return true;
    }

    private sealed class CatalogItem
    {
        public string? Id { get; set; }

        public string? Name { get; set; }
    }
}
