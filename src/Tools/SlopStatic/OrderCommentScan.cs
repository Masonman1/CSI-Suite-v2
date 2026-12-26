using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SlopStatic;

internal static class OrderCommentScan
{
    internal const string Section = "Subscription-order assumptions";

    private static readonly string[] Phrases =
    [
        "must be subscribed before",
        "subscribed before",
        "subscription order",
        "subscription-order",
        "subscribe before",
        "before subscribing",
        "subscribe first"
    ];

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<SourceFile> files, IReadOnlyList<ParsedUnit> units)
    {
        var hits = new List<Hit>();
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path))
            {
                continue;
            }

            foreach (var trivia in unit.Root.DescendantTrivia())
            {
                if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                {
                    continue;
                }

                var text = trivia.ToString();
                if (!Matches(text))
                {
                    continue;
                }

                hits.Add(new Hit(
                    Section,
                    unit.File.Path,
                    "comment",
                    OneLine(text)));
            }
        }

        foreach (var file in files)
        {
            if (!SurfaceScope.IsSurface(file.Path) || !SurfaceScope.IsXaml(file.Path))
            {
                continue;
            }

            if (!Matches(file.Text))
            {
                continue;
            }

            hits.Add(new Hit(
                Section,
                file.Path,
                "markup",
                "Markup contains a subscription-order assumption."));
        }

        return hits;
    }

    private static bool Matches(string text)
    {
        foreach (var phrase in Phrases)
        {
            if (text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string OneLine(string text)
    {
        var collapsed = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return collapsed.Length <= 160 ? collapsed : collapsed[..160];
    }
}
