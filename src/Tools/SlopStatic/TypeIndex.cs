using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SlopStatic;

internal sealed class TypeIndex
{
    private readonly Dictionary<string, Dictionary<string, string>> _members = new(StringComparer.Ordinal);
    private readonly List<EventDecl> _events = [];

    internal IReadOnlyList<EventDecl> Events => _events;

    internal static TypeIndex Build(IReadOnlyList<ParsedUnit> units)
    {
        var index = new TypeIndex();
        foreach (var unit in units)
        {
            foreach (var type in unit.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                index.AddType(type);
            }
        }

        return index;
    }

    internal bool HasType(string typeName)
    {
        return _members.ContainsKey(typeName);
    }

    internal string? MemberType(string typeName, string memberName)
    {
        if (_members.TryGetValue(typeName, out var members) && members.TryGetValue(memberName, out var type))
        {
            return type;
        }

        return null;
    }

    internal string? Resolve(ParsedUnit unit, SyntaxNode node, ExpressionSyntax expression)
    {
        switch (expression)
        {
            case IdentifierNameSyntax identifier:
                return ResolveName(unit, node, identifier.Identifier.ValueText);
            case MemberAccessExpressionSyntax access:
                var owner = Resolve(unit, node, access.Expression);
                if (owner is null)
                {
                    return null;
                }

                return MemberType(owner, access.Name.Identifier.ValueText);
            case ParenthesizedExpressionSyntax paren:
                return Resolve(unit, node, paren.Expression);
            case CastExpressionSyntax cast:
                return SimpleName(cast.Type);
            default:
                return null;
        }
    }

    private void AddType(TypeDeclarationSyntax type)
    {
        var typeName = type.Identifier.ValueText;
        if (!_members.TryGetValue(typeName, out var members))
        {
            members = new Dictionary<string, string>(StringComparer.Ordinal);
            _members.Add(typeName, members);
        }

        foreach (var member in type.Members)
        {
            switch (member)
            {
                case FieldDeclarationSyntax field:
                    AddVariables(members, field.Declaration);
                    break;
                case PropertyDeclarationSyntax property:
                    members[property.Identifier.ValueText] = SimpleName(property.Type) ?? string.Empty;
                    break;
                case EventFieldDeclarationSyntax ev:
                    AddEvents(typeName, ev.Declaration);
                    break;
                case EventDeclarationSyntax ev:
                    _events.Add(new EventDecl(typeName, ev.Identifier.ValueText));
                    break;
            }
        }
    }

    private void AddEvents(string typeName, VariableDeclarationSyntax declaration)
    {
        foreach (var variable in declaration.Variables)
        {
            _events.Add(new EventDecl(typeName, variable.Identifier.ValueText));
        }
    }

    private static void AddVariables(Dictionary<string, string> members, VariableDeclarationSyntax declaration)
    {
        var type = SimpleName(declaration.Type) ?? string.Empty;
        foreach (var variable in declaration.Variables)
        {
            members[variable.Identifier.ValueText] = type;
        }
    }

    private string? ResolveName(ParsedUnit unit, SyntaxNode node, string name)
    {
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case MethodDeclarationSyntax method:
                    var fromMethod = FromParameters(method.ParameterList, name) ?? FromLocals(method, name);
                    if (fromMethod is not null)
                    {
                        return fromMethod;
                    }

                    break;
                case ConstructorDeclarationSyntax constructor:
                    var fromConstructor = FromParameters(constructor.ParameterList, name) ?? FromLocals(constructor, name);
                    if (fromConstructor is not null)
                    {
                        return fromConstructor;
                    }

                    break;
                case LocalFunctionStatementSyntax local:
                    var fromLocal = FromParameters(local.ParameterList, name) ?? FromLocals(local, name);
                    if (fromLocal is not null)
                    {
                        return fromLocal;
                    }

                    break;
                case TypeDeclarationSyntax type:
                    return MemberType(type.Identifier.ValueText, name);
            }
        }

        return null;
    }

    private static string? FromParameters(ParameterListSyntax parameters, string name)
    {
        foreach (var parameter in parameters.Parameters)
        {
            if (parameter.Identifier.ValueText == name)
            {
                return SimpleName(parameter.Type);
            }
        }

        return null;
    }

    private static string? FromLocals(SyntaxNode owner, string name)
    {
        foreach (var declaration in owner.DescendantNodes().OfType<VariableDeclarationSyntax>())
        {
            foreach (var variable in declaration.Variables)
            {
                if (variable.Identifier.ValueText == name)
                {
                    return SimpleName(declaration.Type);
                }
            }
        }

        foreach (var designation in owner.DescendantNodes().OfType<SingleVariableDesignationSyntax>())
        {
            if (designation.Identifier.ValueText != name)
            {
                continue;
            }

            if (designation.Parent is DeclarationPatternSyntax pattern)
            {
                return SimpleName(pattern.Type);
            }

            if (designation.Parent is DeclarationExpressionSyntax expression)
            {
                return SimpleName(expression.Type);
            }
        }

        return null;
    }

    internal static string? SimpleName(TypeSyntax? type)
    {
        switch (type)
        {
            case null:
                return null;
            case NullableTypeSyntax nullable:
                return SimpleName(nullable.ElementType);
            case IdentifierNameSyntax identifier:
                return identifier.Identifier.ValueText;
            case QualifiedNameSyntax qualified:
                return qualified.Right.Identifier.ValueText;
            case PredefinedTypeSyntax predefined:
                return predefined.Keyword.ValueText;
            case GenericNameSyntax generic:
                return generic.Identifier.ValueText;
            default:
                return type.ToString();
        }
    }
}

internal readonly record struct EventDecl(string TypeName, string EventName);
