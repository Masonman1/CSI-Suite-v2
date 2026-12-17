using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchScanner;

internal static class MagicNumberRule
{
    private const string StyleName =
        "MinWidth|MaxWidth|MinHeight|MaxHeight|BorderThickness|CornerRadius|StrokeThickness|FontSize|Margin|Padding|Width|Height";

    private static readonly Regex Attribute = new(
        "\\b(?<prop>" + StyleName + ")\\s*=\\s*\"(?<val>[^\"]*)\"",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly Regex SetterPropertyFirst = new(
        "<Setter\\b[^>]*\\bProperty\\s*=\\s*\"(?<prop>" + StyleName + ")\"[^>]*\\bValue\\s*=\\s*\"(?<val>[^\"]*)\"",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly Regex SetterValueFirst = new(
        "<Setter\\b[^>]*\\bValue\\s*=\\s*\"(?<val>[^\"]*)\"[^>]*\\bProperty\\s*=\\s*\"(?<prop>" + StyleName + ")\"",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly string[] StyleProperties = StyleName.Split('|');

    private static readonly Regex ThemeRoot = new(
        @"^\s*(<\?xml\b[^>]*\?>\s*)?(<!--.*?-->\s*)*<ResourceDictionary\b",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    internal static IReadOnlyList<Finding> Evaluate(IReadOnlyList<CSharpUnit> units, IReadOnlyList<TextFile> xaml)
    {
        var findings = new List<Finding>();
        foreach (var file in xaml)
        {
            if (ThemeRoot.IsMatch(file.Text))
            {
                continue;
            }

            var text = StripComments(file.Text);
            CollectAttributes(file.Path, text, findings);
        }

        foreach (var unit in units)
        {
            CollectAssignments(unit, findings);
        }

        return findings;
    }

    private static void CollectAttributes(string path, string text, List<Finding> findings)
    {
        var reported = new HashSet<int>();
        CollectPattern(path, text, SetterPropertyFirst, reported, findings);
        CollectPattern(path, text, SetterValueFirst, reported, findings);
        CollectPattern(path, text, Attribute, reported, findings);
    }

    private static void CollectPattern(string path, string text, Regex pattern, HashSet<int> reported, List<Finding> findings)
    {
        foreach (Match match in pattern.Matches(text))
        {
            if (!reported.Add(match.Index))
            {
                continue;
            }

            var property = match.Groups["prop"].Value;
            var value = match.Groups["val"].Value;
            if (!IsMagic(value))
            {
                continue;
            }

            var line = LineAt(text, match.Index);
            findings.Add(new Finding(
                "magic-number",
                property + " literal \"" + value + "\" is not sourced from Theme.xaml",
                new[] { new SourceSpan(path, line, line) }));
        }
    }

    private static void CollectAssignments(CSharpUnit unit, List<Finding> findings)
    {
        foreach (var assignment in unit.Tree.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
            {
                continue;
            }

            var name = PropertyName(assignment.Left);
            if (!IsStyleProperty(name))
            {
                continue;
            }

            var literal = DisallowedLiteral(assignment.Right);
            if (literal is null)
            {
                continue;
            }

            findings.Add(new Finding(
                "magic-number",
                name + " literal \"" + literal + "\" is not sourced from Theme.xaml",
                new[] { SyntaxFacts.Span(unit.Path, assignment) }));
        }
    }

    private static string? PropertyName(ExpressionSyntax expression)
    {
        return expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
            _ => null,
        };
    }

    private static bool IsStyleProperty(string? name)
    {
        if (name is null)
        {
            return false;
        }

        foreach (var property in StyleProperties)
        {
            if (property == name)
            {
                return true;
            }
        }

        return false;
    }

    private static string? DisallowedLiteral(ExpressionSyntax expression)
    {
        string? found = null;
        foreach (var literal in expression.DescendantNodesAndSelf().OfType<LiteralExpressionSyntax>())
        {
            if (!literal.IsKind(SyntaxKind.NumericLiteralExpression))
            {
                continue;
            }

            if (!IsStructural(literal.Token.ValueText) && found is null)
            {
                found = literal.Token.ValueText;
            }
        }

        return found;
    }

    private static bool IsMagic(string value)
    {
        if (value.Contains('{', StringComparison.Ordinal) || value.Contains('}', StringComparison.Ordinal))
        {
            return false;
        }

        var parts = value.Split(',');
        if (parts.Length is < 1 or > 4)
        {
            return false;
        }

        foreach (var part in parts)
        {
            var token = part.Trim();
            if (token.Length == 0 || !IsNumber(token))
            {
                return false;
            }

            if (!IsStructural(token))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNumber(string token)
    {
        return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private static bool IsStructural(string token)
    {
        if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        return value is 0d or 1d;
    }

    private static string StripComments(string text)
    {
        return Regex.Replace(text, "<!--.*?-->", "", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    }

    private static int LineAt(string text, int index)
    {
        var line = 1;
        var end = Math.Min(index, text.Length);
        for (var cursor = 0; cursor < end; cursor++)
        {
            if (text[cursor] == '\n')
            {
                line++;
            }
        }

        return line;
    }
}
