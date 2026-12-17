using Microsoft.CodeAnalysis.CSharp;

namespace ArchScanner;

internal static class Scan
{
    internal static IReadOnlyList<Finding> Tree(string root)
    {
        return Analyze(root, diff: null);
    }

    internal static IReadOnlyList<Finding> Diff(string root, string diffText)
    {
        return Analyze(root, DiffMap.Parse(diffText));
    }

    private static IReadOnlyList<Finding> Analyze(string root, DiffMap? diff)
    {
        var units = new List<CSharpUnit>();
        var xaml = new List<TextFile>();
        foreach (var relative in RepoFiles.SourceFiles(root))
        {
            var text = File.ReadAllText(RepoFiles.Full(root, relative));
            if (relative.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                units.Add(new CSharpUnit(relative, CSharpSyntaxTree.ParseText(text, path: relative)));
                continue;
            }

            xaml.Add(new TextFile(relative, text));
        }

        var findings = new List<Finding>();
        findings.AddRange(CopiedHelperRule.Evaluate(units));
        findings.AddRange(DeadCodeRule.Evaluate(units, xaml));
        findings.AddRange(OneOwnerRule.Evaluate(units));
        findings.AddRange(MagicNumberRule.Evaluate(units, xaml));
        findings.AddRange(CatchBoundaryRule.Evaluate(units));
        findings.Sort(Finding.Compare);
        if (diff is null)
        {
            return findings;
        }

        var kept = new List<Finding>();
        foreach (var finding in findings)
        {
            if (Overlaps(diff, finding))
            {
                kept.Add(finding);
            }
        }

        return kept;
    }

    private static bool Overlaps(DiffMap diff, Finding finding)
    {
        foreach (var span in finding.Spans)
        {
            if (diff.Overlaps(span.Path, span.StartLine, span.EndLine))
            {
                return true;
            }
        }

        return false;
    }
}
