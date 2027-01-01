using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal static class ForwardFlagScan
{
    internal const string Section = "Forward then local flag";

    internal static IReadOnlyList<Hit> Evaluate(IReadOnlyList<ParsedUnit> units, TypeIndex index)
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
                var fields = FieldNames(type);
                foreach (var method in type.Members.OfType<MethodDeclarationSyntax>())
                {
                    if (method.Body is null)
                    {
                        continue;
                    }

                    if (!TryMatch(unit, method, fields, index, out var target, out var flag))
                    {
                        continue;
                    }

                    hits.Add(new Hit(
                        Section,
                        unit.File.Path,
                        type.Identifier.ValueText + "." + method.Identifier.ValueText,
                        "Forwards to " + target + " and writes local flag " + flag + "."));
                }
            }
        }

        return hits;
    }

    private static HashSet<string> FieldNames(TypeDeclarationSyntax type)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in type.Members.OfType<FieldDeclarationSyntax>())
        {
            foreach (var variable in field.Declaration.Variables)
            {
                names.Add(variable.Identifier.ValueText);
            }
        }

        return names;
    }

    private static bool TryMatch(
        ParsedUnit unit,
        MethodDeclarationSyntax method,
        HashSet<string> fields,
        TypeIndex index,
        out string target,
        out string flag)
    {
        target = string.Empty;
        flag = string.Empty;
        var body = method.Body!;
        var statements = body.Statements;
        if (statements.Count is < 2 or > 3)
        {
            return false;
        }

        string? foundTarget = null;
        string? foundFlag = null;
        var extras = 0;
        foreach (var statement in statements)
        {
            if (statement is ReturnStatementSyntax)
            {
                extras++;
                continue;
            }

            if (statement is not ExpressionStatementSyntax expression)
            {
                return false;
            }

            if (AssignedField(expression, fields) is string field)
            {
                if (foundFlag is not null)
                {
                    return false;
                }

                foundFlag = field;
                continue;
            }

            if (ForwardedTarget(unit, method, expression, index) is string targetName)
            {
                if (foundTarget is not null)
                {
                    return false;
                }

                foundTarget = targetName;
                continue;
            }

            return false;
        }

        if (foundTarget is null || foundFlag is null || extras > 1)
        {
            return false;
        }

        target = foundTarget;
        flag = foundFlag;
        return true;
    }

    private static string? AssignedField(ExpressionStatementSyntax expression, HashSet<string> fields)
    {
        if (expression.Expression is AssignmentExpressionSyntax assignment
            && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            && FieldName(assignment.Left, fields) is string field)
        {
            return field;
        }

        return null;
    }

    private static string? ForwardedTarget(
        ParsedUnit unit,
        MethodDeclarationSyntax method,
        ExpressionStatementSyntax expression,
        TypeIndex index)
    {
        if (expression.Expression is InvocationExpressionSyntax invocation
            && invocation.Expression is MemberAccessExpressionSyntax access
            && IsOtherType(unit, method, access, index))
        {
            return access.Expression + "." + access.Name.Identifier.ValueText;
        }

        return null;
    }

    private static bool IsOtherType(
        ParsedUnit unit,
        MethodDeclarationSyntax method,
        MemberAccessExpressionSyntax access,
        TypeIndex index)
    {
        if (access.Expression is BaseExpressionSyntax or ThisExpressionSyntax)
        {
            return false;
        }

        if (access.Expression is IdentifierNameSyntax identifier && index.HasType(identifier.Identifier.ValueText))
        {
            return true;
        }

        var receiverType = index.Resolve(unit, method, access.Expression);
        return receiverType is not null && index.HasType(receiverType);
    }

    private static string? FieldName(ExpressionSyntax expression, HashSet<string> fields)
    {
        if (expression is IdentifierNameSyntax identifier && fields.Contains(identifier.Identifier.ValueText))
        {
            return identifier.Identifier.ValueText;
        }

        if (expression is MemberAccessExpressionSyntax access
            && access.Expression is ThisExpressionSyntax
            && fields.Contains(access.Name.Identifier.ValueText))
        {
            return access.Name.Identifier.ValueText;
        }

        return null;
    }
}
