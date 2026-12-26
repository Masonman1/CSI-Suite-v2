using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class EventFanoutScan
{
    internal const string Section = "Event listeners";

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units, TypeIndex index)
    {
        var declared = new Dictionary<string, List<EventDecl>>(StringComparer.Ordinal);
        foreach (var ev in index.Events)
        {
            if (!declared.TryGetValue(ev.EventName, out var list))
            {
                list = [];
                declared.Add(ev.EventName, list);
            }

            list.Add(ev);
        }

        var listeners = new Dictionary<string, List<ListenerSite>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsCSharp(unit.File.Path) || SurfaceScope.IsTest(unit.File.Path))
            {
                continue;
            }

            foreach (var assignment in unit.Root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (!assignment.IsKind(SyntaxKind.AddAssignmentExpression)
                    || assignment.Left is not MemberAccessExpressionSyntax access)
                {
                    continue;
                }

                var eventName = access.Name.Identifier.ValueText;
                if (!declared.TryGetValue(eventName, out var owners))
                {
                    continue;
                }

                var receiverType = index.Resolve(unit, assignment, access.Expression);
                EventDecl? match = null;
                if (receiverType is not null)
                {
                    foreach (var owner in owners)
                    {
                        if (owner.TypeName == receiverType)
                        {
                            match = owner;
                            break;
                        }
                    }
                }
                else if (owners.Count == 1)
                {
                    match = owners[0];
                }

                if (match is null)
                {
                    continue;
                }

                var key = match.Value.TypeName + "." + match.Value.EventName;
                if (!listeners.TryGetValue(key, out var sites))
                {
                    sites = [];
                    listeners.Add(key, sites);
                }

                sites.Add(new ListenerSite(unit.File.Path, EnclosingMember(assignment), assignment.Right.ToString()));
            }
        }

        var declarationPath = DeclarationPaths(units);
        var hits = new List<Hit>();
        foreach (var pair in listeners)
        {
            if (pair.Value.Count < 3)
            {
                continue;
            }

            declarationPath.TryGetValue(pair.Key, out var path);
            path ??= pair.Value[0].Path;
            var notes = pair.Value
                .Select(static site => site.Path + " " + site.Member)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(static text => text, StringComparer.Ordinal);
            hits.Add(new Hit(
                Section,
                path,
                pair.Key,
                pair.Value.Count + " listeners: " + string.Join("; ", notes) + "."));
        }

        return hits;
    }

    private static Dictionary<string, string> DeclarationPaths(IReadOnlyList<ParsedUnit> units)
    {
        var paths = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (!SurfaceScope.IsSurface(unit.File.Path) || !SurfaceScope.IsCSharp(unit.File.Path))
            {
                continue;
            }

            foreach (var type in unit.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                foreach (var field in type.Members.OfType<EventFieldDeclarationSyntax>())
                {
                    foreach (var variable in field.Declaration.Variables)
                    {
                        paths[type.Identifier.ValueText + "." + variable.Identifier.ValueText] = unit.File.Path;
                    }
                }

                foreach (var ev in type.Members.OfType<EventDeclarationSyntax>())
                {
                    paths[type.Identifier.ValueText + "." + ev.Identifier.ValueText] = unit.File.Path;
                }
            }
        }

        return paths;
    }

    private static string EnclosingMember(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case MethodDeclarationSyntax method:
                    return method.Identifier.ValueText;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.Identifier.ValueText;
            }
        }

        return "(top-level)";
    }

    private readonly record struct ListenerSite(string Path, string Member, string Handler);
}
