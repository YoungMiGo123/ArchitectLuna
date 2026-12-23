using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Naming;

/// <summary>
/// Infers sensible default FluentValidation rule fragments from a field's declared type and
/// name, so validators are useful without requiring an explicit `--rule` for every field. Each
/// entry has the same shape <see cref="FieldModel.Rules"/> expects: a full rule-method call
/// including parentheses (e.g. "NotEmpty()"), ready to splice after "RuleFor(x => x.Field)".
///
/// Defaults are additive: <see cref="RulesFor"/> puts hand-authored rules after them, and drops a
/// default the field already spells out (on its own, or chained like "NotEmpty().WithMessage(...)").
/// </summary>
public static class DefaultValidationRules
{
    /// <summary>What the generated validator checks for a field: defaults, then its own rules.</summary>
    public static IReadOnlyList<string> RulesFor(FieldModel field) =>
        DefaultsFor(field)
            .Where(d => !field.Rules.Any(r => r.StartsWith(d, StringComparison.Ordinal)))
            .Concat(field.Rules.Select(r => CastNumbers(r, field.Type)))
            .Distinct()
            .ToList();

    /// <summary>The comparison rules whose arguments must have the field's own type.</summary>
    private static readonly string[] ComparisonRules =
        ["GreaterThan", "GreaterThanOrEqualTo", "LessThan", "LessThanOrEqualTo", "InclusiveBetween", "ExclusiveBetween", "Equal", "NotEqual"];

    /// <summary>
    /// A plain number in a comparison rule is an int (or a double) to C#, and FluentValidation's generic
    /// rules then don't fit a short, byte or float field (CS1929). Those numbers get a cast to the field's
    /// type: <c>InclusiveBetween(1950, 2100)</c> on a short becomes <c>InclusiveBetween((short)1950, (short)2100)</c>.
    /// Other types, and arguments that aren't plain numbers (<c>x => x.StartDate</c>), are left alone.
    /// </summary>
    public static string CastNumbers(string rule, string fieldType)
    {
        var type = fieldType.Trim().TrimEnd('?');
        if (type is not ("short" or "byte" or "sbyte" or "ushort" or "float"))
        {
            return rule;
        }

        var open = rule.IndexOf('(');
        var close = open < 0 ? -1 : MatchingParenthesis(rule, open);
        if (open <= 0 || close < 0 || !ComparisonRules.Contains(rule[..open].Trim(), StringComparer.Ordinal))
        {
            return rule;
        }

        var arguments = rule[(open + 1)..close].Split(',');
        if (!arguments.All(a => System.Text.RegularExpressions.Regex.IsMatch(a.Trim(), @"^-?\d+(\.\d+)?[fFdDmM]?$")))
        {
            return rule;
        }

        var cast = string.Join(", ", arguments.Select(a => $"({type}){a.Trim().TrimEnd('f', 'F', 'd', 'D', 'm', 'M')}"));
        return $"{rule[..(open + 1)]}{cast}{rule[close..]}";
    }

    private static int MatchingParenthesis(string text, int open)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            depth += text[i] switch { '(' => 1, ')' => -1, _ => 0 };
            if (depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    public static IReadOnlyList<string> DefaultsFor(FieldModel field)
    {
        var type = field.Type.Trim();
        var isNullable = type.EndsWith('?');
        var bareType = isNullable ? type[..^1] : type;
        var name = field.Name;

        var rules = new List<string>();
        if (field.Values is not null)
        {
            // JSON may hold a number, or leave the field out.
            rules.Add($"IsInEnum().WithMessage(\"Use one of: {string.Join(", ", field.Values)}.\")");
        }

        switch (bareType)
        {
            case "string":
                if (!isNullable)
                {
                    rules.Add("NotEmpty()");
                }

                if (ContainsIgnoreCase(name, "email"))
                {
                    rules.Add("EmailAddress()");
                }

                if (ContainsIgnoreCase(name, "currency"))
                {
                    rules.Add("MaximumLength(3)");
                }

                break;

            // A left-out date arrives as 0001-01-01. (Not TimeOnly or TimeSpan: midnight and zero are real values.)
            case "DateTime":
            case "DateTimeOffset":
            case "DateOnly":
            case "Guid":
                if (!isNullable)
                {
                    rules.Add("NotEmpty()");
                }

                break;

            case "int":
            case "long":
            case "decimal":
                if (EqualsIgnoreCase(name, "pageSize") || EqualsIgnoreCase(name, "pageNumber"))
                {
                    rules.Add("GreaterThan(0)");
                }

                break;
        }

        return rules;
    }

    private static bool ContainsIgnoreCase(string value, string term) =>
        value.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static bool EqualsIgnoreCase(string value, string term) =>
        string.Equals(value, term, StringComparison.OrdinalIgnoreCase);
}
