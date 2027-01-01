namespace ArchScanner;

internal sealed class TextFile
{
    internal TextFile(string path, string text)
    {
        Path = path;
        Text = text;
    }

    internal string Path { get; }

    internal string Text { get; }
}
