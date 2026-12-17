using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchScanner;

internal static class CatchBoundaryRule
{
    internal static IReadOnlyList<Finding> Evaluate(IReadOnlyList<CSharpUnit> units)
    {
        var findings = new List<Finding>();
        foreach (var unit in units)
        {
            if (!RepoFiles.IsLibrary(unit.Path))
            {
                continue;
            }

            foreach (var clause in unit.Tree.GetRoot().DescendantNodes().OfType<CatchClauseSyntax>())
            {
                if (IsEmpty(clause))
                {
                    findings.Add(new Finding(
                        "empty-catch",
                        "empty catch in " + Site(clause),
                        new[] { SyntaxFacts.Span(unit.Path, clause) }));
                }

                if (IsBroad(clause) && !Rethrows(clause) && !IsPersistence(clause))
                {
                    findings.Add(new Finding(
                        "broad-catch",
                        "broad catch in " + Site(clause) + " does not rethrow",
                        new[] { SyntaxFacts.Span(unit.Path, clause) }));
                }

                if (Allowed(clause, unit.Path))
                {
                    continue;
                }

                findings.Add(new Finding(
                    "catch-boundary",
                    "catch in " + Site(clause) + " is outside a host boundary",
                    new[] { SyntaxFacts.Span(unit.Path, clause) }));
            }
        }

        return findings;
    }

    private static bool Allowed(CatchClauseSyntax clause, string path)
    {
        if (Rethrows(clause) || IsPersistence(clause))
        {
            return true;
        }

        foreach (var ancestor in clause.Ancestors())
        {
            switch (ancestor)
            {
                case MethodDeclarationSyntax method when BoundaryMethod(method, path):
                    return true;
                case ConstructorDeclarationSyntax ctor when SyntaxFacts.HasPublic(ctor.Modifiers):
                    return true;
                case AccessorDeclarationSyntax accessor when PublicAccessor(accessor):
                    return true;
            }
        }

        return false;
    }

    private static bool IsEmpty(CatchClauseSyntax clause)
    {
        return clause.Block.Statements.Count == 0;
    }

    private static bool IsBroad(CatchClauseSyntax clause)
    {
        if (clause.Declaration is null)
        {
            return true;
        }

        var type = SyntaxFacts.NameText(clause.Declaration.Type);
        return type == "Exception" || type.EndsWith(".Exception", StringComparison.Ordinal);
    }

    private static bool Rethrows(CatchClauseSyntax clause)
    {
        return clause.Block.DescendantNodes().OfType<ThrowStatementSyntax>().Any();
    }

    private static bool IsPersistence(CatchClauseSyntax clause)
    {
        var type = clause.Declaration?.Type is null ? "" : SyntaxFacts.NameText(clause.Declaration.Type);
        var filter = clause.Filter is null ? "" : SyntaxFacts.Tokens(clause.Filter);
        return type.Contains("PersistenceFault", StringComparison.Ordinal)
            || filter.Contains("PersistenceFault", StringComparison.Ordinal);
    }

    private static bool BoundaryMethod(MethodDeclarationSyntax method, string path)
    {
        return SyntaxFacts.HasPublic(method.Modifiers) || IsEventHandler(method, path);
    }

    private static bool IsEventHandler(MethodDeclarationSyntax method, string path)
    {
        var sender = false;
        var args = false;
        foreach (var parameter in method.ParameterList.Parameters)
        {
            if (parameter.Identifier.ValueText == "sender")
            {
                sender = true;
            }

            var type = parameter.Type is null ? "" : SyntaxFacts.NameText(parameter.Type);
            if (type.EndsWith("EventArgs", StringComparison.Ordinal))
            {
                args = true;
            }
        }

        if (sender && args)
        {
            return true;
        }

        return path.EndsWith(".xaml.cs", StringComparison.Ordinal)
            && method.Identifier.ValueText.StartsWith("On", StringComparison.Ordinal);
    }

    private static bool PublicAccessor(AccessorDeclarationSyntax accessor)
    {
        return accessor.Parent?.Parent is MemberDeclarationSyntax member && SyntaxFacts.HasPublic(member.Modifiers);
    }

    private static string Site(CatchClauseSyntax clause)
    {
        var method = clause.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        if (method is not null)
        {
            return Qualify(method, method.Identifier.ValueText);
        }

        var ctor = clause.Ancestors().OfType<ConstructorDeclarationSyntax>().FirstOrDefault();
        if (ctor is not null)
        {
            return Qualify(ctor, ctor.Identifier.ValueText);
        }

        return "a library member";
    }

    private static string Qualify(SyntaxNode node, string member)
    {
        var type = SyntaxFacts.QualifiedType(node);
        if (type.Length == 0)
        {
            return member;
        }

        return type + "." + member;
    }
}
