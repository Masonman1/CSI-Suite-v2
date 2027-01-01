namespace SlopStatic;

internal static class SlopStaticCommand
{
    internal const string Usage =
        """
        SlopStatic scans the committed tree, with focus on src/Libs/PdfViewer/Surface/, and writes .ai/slop-static.md.

          dotnet run --project src/Tools/SlopStatic -- <repo-root>

        The tool is report-only. It does not edit source.

        """;

    internal static int Execute(string[] args, TextWriter output)
    {
        if (args.Length == 1 && args[0] is "--help" or "-h")
        {
            output.Write(Usage);
            return 0;
        }

        var root = args.Length == 0 ? Directory.GetCurrentDirectory() : args[0];
        if (args.Length > 1 || !Directory.Exists(root))
        {
            output.Write(Usage);
            return 2;
        }

        string head;
        IReadOnlyList<SourceFile> files;
        try
        {
            head = CommittedTree.Head(root);
            files = CommittedTree.Load(root);
        }
        catch (InvalidOperationException ex)
        {
            output.WriteLine(ex.Message);
            return 2;
        }

        var hits = SlopStaticScan.Evaluate(files);
        var report = MarkdownReport.Write(head, hits);
        var path = Path.Combine(root, ".ai", "slop-static.md");
        var directory = Path.GetDirectoryName(path);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, report);
        output.WriteLine(path);
        output.WriteLine("Hits: " + hits.Count);
        return 0;
    }
}
