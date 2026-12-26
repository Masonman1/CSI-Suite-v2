using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class LiveToolSwitchScan
{
    internal const string Section = "Live ToolSwitch reads";

    private static readonly HashSet<string> LiveMembers = new(StringComparer.Ordinal)
    {
        "Kind",
        "Active",
        "Switching"
    };

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units, TypeIndex index)
    {
        var handlers = HandlerMethods(units);
        var hits = new List<Hit>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path) || !SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var access in unit.Root.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
            {
                var member = access.Name.Identifier.ValueText;
                if (!LiveMembers.Contains(member))
                {
                    continue;
                }

                var receiverType = index.Resolve(unit, access, access.Expression);
                if (receiverType != "ToolSwitch")
                {
                    continue;
                }

                var method = EnclosingMethod(access);
                var owner = EnclosingType(access);
                if (method is not null && handlers.Contains(owner + "." + method))
                {
                    continue;
                }
                var site = owner + "." + (method ?? EnclosingConstructor(access) ?? "(member)");
                var key = unit.File.Path + "|" + site + "|" + member;
                if (!seen.Add(key))
                {
                    continue;
                }

                hits.Add(new Hit(
                    Section,
                    unit.File.Path,
                    site,
                    "Reads ToolSwitch." + member + " outside a Switched or ExitedToIdle handler."));
            }
        }

        return hits;
    }

    private static HashSet<string> HandlerMethods(IReadOnlyList<ParsedUnit> units)
    {
        var handlers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var assignment in unit.Root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (assignment.Left is not MemberAccessExpressionSyntax access)
                {
                    continue;
                }

                var eventName = access.Name.Identifier.ValueText;
                if (eventName is not ("Switched" or "ExitedToIdle"))
                {
                    continue;
                }

                if (assignment.Right is IdentifierNameSyntax identifier)
                {
                    var type = EnclosingType(assignment);
                    handlers.Add(type + "." + identifier.Identifier.ValueText);
                }
            }
        }

        return handlers;
    }

    private static string? EnclosingMethod(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is MethodDeclarationSyntax method)
            {
                return method.Identifier.ValueText;
            }
        }

        return null;
    }

    private static string? EnclosingConstructor(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is ConstructorDeclarationSyntax constructor)
            {
                return constructor.Identifier.ValueText;
            }
        }

        return null;
    }

    private static string EnclosingType(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is TypeDeclarationSyntax type)
            {
                return type.Identifier.ValueText;
            }
        }

        return "(type)";
    }
}
