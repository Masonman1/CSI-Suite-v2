using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class SubscribeFanoutScan
{
    internal const string Section = "Subscribe fan-out";

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units)
    {
        var hits = new List<Hit>();
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path) || !SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var type in unit.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                foreach (var method in type.Members.OfType<MethodDeclarationSyntax>())
                {
                    if (!IsSubscribeMethod(method.Identifier.ValueText))
                    {
                        continue;
                    }

                    var sources = Sources(method);
                    if (sources.Count < 3)
                    {
                        continue;
                    }

                    hits.Add(new Hit(
                        Section,
                        unit.File.Path,
                        type.Identifier.ValueText + "." + method.Identifier.ValueText,
                        "Attaches to " + sources.Count + " distinct sources: " + string.Join(", ", sources) + "."));
                }
            }
        }

        return hits;
    }

    private static bool IsSubscribeMethod(string name)
    {
        return name.Equals("Subscribe", StringComparison.Ordinal)
            || name.Equals("Unsubscribe", StringComparison.Ordinal)
            || name.StartsWith("Subscribe", StringComparison.Ordinal)
            || name.StartsWith("Unsubscribe", StringComparison.Ordinal);
    }

    private static List<string> Sources(MethodDeclarationSyntax method)
    {
        var sources = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var assignment in method.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (!assignment.IsKind(SyntaxKind.AddAssignmentExpression)
                && !assignment.IsKind(SyntaxKind.SubtractAssignmentExpression)
                && !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
            {
                continue;
            }

            if (assignment.Left is not MemberAccessExpressionSyntax access)
            {
                continue;
            }

            if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && access.Name.Identifier.ValueText is not ("Attach" or "Report"))
            {
                continue;
            }

            sources.Add(access.Expression.ToString());
        }

        return [.. sources];
    }
}
