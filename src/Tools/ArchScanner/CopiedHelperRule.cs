using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchScanner;

internal static class CopiedHelperRule
{
    private const int MinimumBodyTokens = 12;

    internal static IReadOnlyList<Finding> Evaluate(IReadOnlyList<CSharpUnit> units)
    {
        var groups = new Dictionary<string, List<MethodSite>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var site in Bodies(unit))
            {
                if (!groups.TryGetValue(site.Body, out var sites))
                {
                    sites = new List<MethodSite>();
                    groups.Add(site.Body, sites);
                }

                sites.Add(site);
            }
        }

        var findings = new List<Finding>();
        foreach (var sites in groups.Values)
        {
            if (sites.Count < 2)
            {
                continue;
            }

            sites.Sort(static (left, right) =>
            {
                var path = string.CompareOrdinal(left.Span.Path, right.Span.Path);
                if (path != 0)
                {
                    return path;
                }

                return left.Span.StartLine.CompareTo(right.Span.StartLine);
            });
            var described = new List<string>(sites.Count);
            var spans = new List<SourceSpan>(sites.Count);
            foreach (var site in sites)
            {
                described.Add($"{site.Name} ({site.Span.Path}:{site.Span.StartLine})");
                spans.Add(site.Span);
            }

            findings.Add(new Finding(
                "copied-helper",
                "same method body in " + string.Join(" and ", described),
                spans));
        }

        return findings;
    }

    private static IEnumerable<MethodSite> Bodies(CSharpUnit unit)
    {
        var root = unit.Tree.GetRoot();
        foreach (var node in root.DescendantNodes())
        {
            var body = BodyOf(node);
            if (body is null)
            {
                continue;
            }

            var tokens = SyntaxFacts.TokenCount(body);
            if (tokens < MinimumBodyTokens || (body is BlockSyntax block && block.Statements.Count < 2))
            {
                continue;
            }

            var name = NameOf(node);
            if (name.Length == 0)
            {
                continue;
            }

            yield return new MethodSite(name, SyntaxFacts.Tokens(body), SyntaxFacts.Span(unit.Path, node));
        }
    }

    private static string SimpleName(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            LocalFunctionStatementSyntax local => local.Identifier.ValueText,
            _ => "",
        };
    }

    private static SyntaxNode? BodyOf(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
            LocalFunctionStatementSyntax local => (SyntaxNode?)local.Body ?? local.ExpressionBody?.Expression,
            _ => null,
        };
    }

    private static string NameOf(SyntaxNode node)
    {
        var type = SyntaxFacts.QualifiedType(node);
        var member = SimpleName(node);
        if (member.Length == 0)
        {
            return "";
        }

        if (type.Length == 0)
        {
            return member;
        }

        return type + "." + member;
    }

    private sealed class MethodSite
    {
        internal MethodSite(string name, string body, SourceSpan span)
        {
            Name = name;
            Body = body;
            Span = span;
        }

        internal string Name { get; }

        internal string Body { get; }

        internal SourceSpan Span { get; }
    }
}
