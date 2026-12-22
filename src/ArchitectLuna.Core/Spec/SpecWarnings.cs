using ArchitectLuna.Core.Generation;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// Things in a valid spec that probably won't compile: a type or a validation rule nobody has heard of.
/// Warnings, not errors, because a solution can have types and rules of its own.
/// </summary>
public static class SpecWarnings
{
    public static IReadOnlyList<SpecDiagnostic> Check(SolutionSpec spec, SpecSource source)
    {
        var warnings = new List<SpecDiagnostic>();
        var enums = spec.Features
            .SelectMany(f => f.Entities.Select(e => (Owner: e.Name, e.Fields)).Concat(f.Commands.Select(c => (Owner: c.Name, c.Fields))))
            .SelectMany(x => x.Fields.Where(f => EnumTypes.IsEnum(f.Type)).Select(f => x.Owner + f.Name));
        var known = SpecDefinition.KnownTypes.Concat(enums).Append("enum").ToHashSet(StringComparer.Ordinal);
        foreach (var feature in spec.Features)
        {
            foreach (var field in feature.Entities.SelectMany(e => e.Fields).Concat(feature.Commands.SelectMany(c => c.Fields)))
            {
                CheckType(field, field.Type);
                CheckRules(field, field.Rules);
            }

            foreach (var param in feature.Queries.SelectMany(q => q.Params.Concat(q.ResultFields ?? Array.Empty<ParamSpec>()))
                .Concat(feature.Commands.SelectMany(c => c.ResultFields ?? Array.Empty<ParamSpec>())))
            {
                CheckType(param, param.Type);
                CheckRules(param, param.Rules ?? Array.Empty<string>());
            }
        }

        return warnings;

        void CheckType(object element, string type)
        {
            foreach (var name in NamesIn(type).Where(n => !known.Contains(n)))
            {
                warnings.Add(source.Diagnostic(
                    SpecErrorCodes.UnknownType,
                    $"type '{name}' isn't one ArchitectLuna knows. Fine if it is your own type and every project can see it; otherwise the solution won't build.",
                    element,
                    SpecSuggestions.Closest(name, known),
                    "type"));
            }
        }

        void CheckRules(object element, IReadOnlyList<string> rules)
        {
            for (var i = 0; i < rules.Count; i++)
            {
                foreach (var name in MethodsIn(rules[i]).Where(n => !SpecDefinition.KnownRules.Contains(n)))
                {
                    warnings.Add(source.Diagnostic(
                        SpecErrorCodes.UnknownRule,
                        $"rule '{name}' isn't a FluentValidation rule. Fine if it is your own extension method; otherwise the solution won't build.",
                        element,
                        SpecSuggestions.Closest(name, SpecDefinition.KnownRules),
                        "rules",
                        i));
                }
            }
        }
    }

    /// <summary>The type names in <c>List&lt;string&gt;?</c> or <c>byte[]</c>: List and string, or byte.</summary>
    private static IEnumerable<string> NamesIn(string type) =>
        type.Split(new[] { '<', '>', ',', '[', ']', '?', ' ' }, StringSplitOptions.RemoveEmptyEntries).Distinct();

    /// <summary>
    /// The methods a rule calls itself: NotEmpty and WithMessage in <c>NotEmpty().WithMessage("Call (us)")</c>,
    /// not what is inside their parentheses or in a string.
    /// </summary>
    private static IEnumerable<string> MethodsIn(string rule)
    {
        var depth = 0;
        var start = -1;
        for (var i = 0; i < rule.Length; i++)
        {
            var c = rule[i];
            if (c is '"' or '\'')
            {
                i = EndOfLiteral(rule, i);
                start = -1;
            }
            else if (char.IsLetterOrDigit(c) || c == '_')
            {
                start = start < 0 ? i : start;
            }
            else
            {
                if (depth == 0 && start >= 0 && c is '(' or '<')
                {
                    yield return rule[start..i];
                }

                start = -1;
                depth += c == '(' ? 1 : c == ')' ? -1 : 0;
                if (c == '<' && depth == 0)
                {
                    i = Math.Max(i, rule.IndexOf('>', i)); // type arguments
                }
            }
        }
    }

    private static int EndOfLiteral(string text, int open)
    {
        var verbatim = open > 0 && text[open - 1] == '@';
        for (var i = open + 1; i < text.Length; i++)
        {
            if (text[i] == '\\' && !verbatim)
            {
                i++;
            }
            else if (text[i] == text[open])
            {
                return i;
            }
        }

        return text.Length;
    }
}
