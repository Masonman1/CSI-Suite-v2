using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Diagnostics.CodeAnalysis;

namespace ArchScanner;

internal static class DeadCodeRule
{
    internal static IReadOnlyList<Finding> Evaluate(IReadOnlyList<CSharpUnit> units, IReadOnlyList<TextFile> xaml)
    {
        var findings = new List<Finding>();
        var counts = IdentifierCounts(units, xaml);
        foreach (var unit in units)
        {
            var root = unit.Tree.GetRoot();
            CollectUnused(unit.Path, root, counts, findings);
            CollectUnreachable(unit.Path, root, findings);
        }

        return findings;
    }

    private static Dictionary<string, int> IdentifierCounts(IReadOnlyList<CSharpUnit> units, IReadOnlyList<TextFile> xaml)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var token in unit.Tree.GetRoot().DescendantTokens())
            {
                if (token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText.Length > 0)
                {
                    Add(counts, token.ValueText);
                }
            }
        }

        foreach (var file in xaml)
        {
            var length = file.Text.Length;
            var index = 0;
            while (index < length)
            {
                if (!IsIdentifierStart(file.Text[index]))
                {
                    index++;
                    continue;
                }

                var start = index;
                index++;
                while (index < length && IsIdentifierPart(file.Text[index]))
                {
                    index++;
                }

                Add(counts, file.Text[start..index]);
            }
        }

        return counts;
    }

    private static void Add(Dictionary<string, int> counts, string name)
    {
        counts.TryGetValue(name, out var count);
        counts[name] = count + 1;
    }

    private static void CollectUnused(string path, SyntaxNode root, Dictionary<string, int> counts, List<Finding> findings)
    {
        foreach (var member in root.DescendantNodes().OfType<MemberDeclarationSyntax>())
        {
            if (!IsPrivate(member))
            {
                continue;
            }

            switch (member)
            {
                case MethodDeclarationSyntax method:
                    Consider(path, method, method.Identifier, "method", counts, findings);
                    break;
                case PropertyDeclarationSyntax property:
                    Consider(path, property, property.Identifier, "property", counts, findings);
                    break;
                case EventDeclarationSyntax ev:
                    Consider(path, ev, ev.Identifier, "event", counts, findings);
                    break;
                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                    {
                        Consider(path, variable, variable.Identifier, "field", counts, findings);
                    }

                    break;
                case EventFieldDeclarationSyntax ev:
                    foreach (var variable in ev.Declaration.Variables)
                    {
                        Consider(path, variable, variable.Identifier, "event", counts, findings);
                    }

                    break;
                case BaseTypeDeclarationSyntax type:
                    Consider(path, type, type.Identifier, "type", counts, findings);
                    break;
                case DelegateDeclarationSyntax deleg:
                    Consider(path, deleg, deleg.Identifier, "type", counts, findings);
                    break;
            }
        }
    }

    private static void Consider(
        string path,
        SyntaxNode member,
        SyntaxToken identifier,
        string kind,
        Dictionary<string, int> counts,
        List<Finding> findings)
    {
        var name = identifier.ValueText;
        if (name.Length == 0 || name.Contains('<', StringComparison.Ordinal))
        {
            return;
        }

        if (member is MethodDeclarationSyntax method && IsEntryPoint(method))
        {
            return;
        }

        if (member is MethodDeclarationSyntax declared && declared.ExplicitInterfaceSpecifier is not null)
        {
            return;
        }

        counts.TryGetValue(name, out var count);
        if (count != 1)
        {
            return;
        }

        var owner = SyntaxFacts.QualifiedType(member);
        var display = owner.Length == 0 ? name : owner + "." + name;
        findings.Add(new Finding(
            "dead-code",
            "unused private " + kind + " " + display,
            new[] { SyntaxFacts.Span(path, member) }));
    }

    private static bool IsEntryPoint(MethodDeclarationSyntax method)
    {
        return method.Identifier.ValueText == "Main" && method.Modifiers.Any(SyntaxKind.StaticKeyword);
    }

    private static bool IsPrivate(MemberDeclarationSyntax member)
    {
        var modifiers = member.Modifiers;
        if (modifiers.Any(SyntaxKind.PublicKeyword)
            || modifiers.Any(SyntaxKind.InternalKeyword)
            || modifiers.Any(SyntaxKind.ProtectedKeyword))
        {
            return false;
        }

        if (modifiers.Any(SyntaxKind.PrivateKeyword))
        {
            return true;
        }

        if (member.Parent is BaseNamespaceDeclarationSyntax or CompilationUnitSyntax or InterfaceDeclarationSyntax)
        {
            return false;
        }

        return member is not BaseTypeDeclarationSyntax || member.Parent is BaseTypeDeclarationSyntax;
    }

    private static void CollectUnreachable(string path, SyntaxNode root, List<Finding> findings)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case MethodDeclarationSyntax method when method.Body is not null && method.Parent is not LocalFunctionStatementSyntax:
                    Walk(method.Body, path, findings);
                    break;
                case ConstructorDeclarationSyntax ctor when ctor.Body is not null:
                    Walk(ctor.Body, path, findings);
                    break;
                case AccessorDeclarationSyntax accessor when accessor.Body is not null:
                    Walk(accessor.Body, path, findings);
                    break;
                case OperatorDeclarationSyntax op when op.Body is not null:
                    Walk(op.Body, path, findings);
                    break;
                case AnonymousFunctionExpressionSyntax function when function.Body is BlockSyntax block:
                    Walk(block, path, findings);
                    break;
            }
        }
    }

    [SuppressMessage("NDepend", "ND1003:AvoidMethodsTooBigTooComplex", Justification = "single-concern unreachable-statement walker.")]
    private static bool Walk(StatementSyntax statement, string path, List<Finding> findings)
    {
        switch (statement)
        {
            case BlockSyntax block:
                return WalkList(block.Statements, path, findings);
            case ReturnStatementSyntax:
            case ThrowStatementSyntax:
            case BreakStatementSyntax:
            case ContinueStatementSyntax:
            case GotoStatementSyntax:
                return true;
            case YieldStatementSyntax yieldStatement:
                return yieldStatement.IsKind(SyntaxKind.YieldBreakStatement);
            case IfStatementSyntax ifStatement:
                return WalkIf(ifStatement, path, findings);
            case WhileStatementSyntax whileStatement:
                WalkConditionalLoop(whileStatement.Condition, whileStatement.Statement, path, findings);
                return false;
            case DoStatementSyntax doStatement:
                Walk(doStatement.Statement, path, findings);
                return false;
            case ForStatementSyntax forStatement:
                if (forStatement.Condition is not null && ConstantBool(forStatement.Condition) == false)
                {
                    Mark(forStatement.Statement, path, findings);
                }
                else
                {
                    Walk(forStatement.Statement, path, findings);
                }

                return false;
            case ForEachStatementSyntax forEach:
                Walk(forEach.Statement, path, findings);
                return false;
            case ForEachVariableStatementSyntax forEach:
                Walk(forEach.Statement, path, findings);
                return false;
            case LockStatementSyntax lockStatement:
                return Walk(lockStatement.Statement, path, findings);
            case UsingStatementSyntax usingStatement:
                return Walk(usingStatement.Statement, path, findings);
            case FixedStatementSyntax fixedStatement:
                return Walk(fixedStatement.Statement, path, findings);
            case CheckedStatementSyntax checkedStatement:
                return Walk(checkedStatement.Block, path, findings);
            case UnsafeStatementSyntax unsafeStatement:
                return Walk(unsafeStatement.Block, path, findings);
            case TryStatementSyntax tryStatement:
                Walk(tryStatement.Block, path, findings);
                foreach (var catchClause in tryStatement.Catches)
                {
                    Walk(catchClause.Block, path, findings);
                }

                if (tryStatement.Finally is not null)
                {
                    Walk(tryStatement.Finally.Block, path, findings);
                }

                return false;
            case SwitchStatementSyntax switchStatement:
                return WalkSwitch(switchStatement, path, findings);
            case LocalFunctionStatementSyntax local when local.Body is not null:
                Walk(local.Body, path, findings);
                return false;
            case LabeledStatementSyntax labeled:
                return Walk(labeled.Statement, path, findings);
            default:
                return false;
        }
    }

    private static bool WalkList(SyntaxList<StatementSyntax> statements, string path, List<Finding> findings)
    {
        var exited = false;
        foreach (var statement in statements)
        {
            if (exited)
            {
                Mark(statement, path, findings);
                continue;
            }

            if (Walk(statement, path, findings))
            {
                exited = true;
            }
        }

        return exited;
    }

    private static bool WalkIf(IfStatementSyntax ifStatement, string path, List<Finding> findings)
    {
        var constant = ConstantBool(ifStatement.Condition);
        if (constant == false)
        {
            Mark(ifStatement.Statement, path, findings);
            return ifStatement.Else is not null && Walk(ifStatement.Else.Statement, path, findings);
        }

        if (constant == true)
        {
            var thenExits = Walk(ifStatement.Statement, path, findings);
            if (ifStatement.Else is not null)
            {
                Mark(ifStatement.Else.Statement, path, findings);
            }

            return thenExits;
        }

        var exits = Walk(ifStatement.Statement, path, findings);
        if (ifStatement.Else is null)
        {
            return false;
        }

        return exits && Walk(ifStatement.Else.Statement, path, findings);
    }

    private static void WalkConditionalLoop(ExpressionSyntax condition, StatementSyntax body, string path, List<Finding> findings)
    {
        if (ConstantBool(condition) == false)
        {
            Mark(body, path, findings);
            return;
        }

        Walk(body, path, findings);
    }

    private static bool WalkSwitch(SwitchStatementSyntax switchStatement, string path, List<Finding> findings)
    {
        var allExit = switchStatement.Sections.Count > 0;
        var hasDefault = false;
        foreach (var section in switchStatement.Sections)
        {
            foreach (var label in section.Labels)
            {
                if (label is DefaultSwitchLabelSyntax)
                {
                    hasDefault = true;
                }
            }

            if (!WalkList(section.Statements, path, findings))
            {
                allExit = false;
            }
        }

        return allExit && hasDefault;
    }

    private static bool? ConstantBool(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        if (expression.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            return true;
        }

        if (expression.IsKind(SyntaxKind.FalseLiteralExpression))
        {
            return false;
        }

        return null;
    }

    private static void Mark(StatementSyntax statement, string path, List<Finding> findings)
    {
        findings.Add(new Finding(
            "dead-code",
            "unreachable branch",
            new[] { SyntaxFacts.Span(path, statement) }));
    }

    private static bool IsIdentifierStart(char value)
    {
        return value is '_' or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z');
    }

    private static bool IsIdentifierPart(char value)
    {
        return IsIdentifierStart(value) || value is >= '0' and <= '9';
    }
}
