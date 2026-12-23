using System.Globalization;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The size a string column gets from the field's own validation rules, so the database enforces what the
/// validator checks (docs/plans/017, gap 14): <c>MaximumLength(n)</c>, <c>Length(min, n)</c> or <c>Length(n)</c>,
/// written in the spec or added by default (<see cref="DefaultValidationRules"/>, such as a currency's 3).
/// </summary>
public static partial class ColumnSizes
{
    /// <summary>The longest value a string field allows by its rules (the smallest limit if it has several), or null for no limit.</summary>
    public static int? MaxLength(FieldModel field)
    {
        if (field.Values is not null || field.Type.Trim().TrimEnd('?').Trim() != "string")
        {
            return null;
        }

        int? smallest = null;
        foreach (var rule in DefaultValidationRules.RulesFor(field))
        {
            var match = LimitPattern().Match(rule);
            if (match.Success && int.TryParse(match.Groups["max"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var max) && max > 0)
            {
                smallest = smallest is null ? max : Math.Min(smallest.Value, max);
            }
        }

        return smallest;
    }

    // MaximumLength(n), Length(n), Length(min, n): the last number is the limit.
    [GeneratedRegex(@"^\s*(?:MaximumLength\(\s*(?<max>\d+)\s*\)|Length\(\s*(?:\d+\s*,\s*)?(?<max>\d+)\s*\))\s*$")]
    private static partial Regex LimitPattern();
}
