namespace ArchitectLuna.Core.Spec;

/// <summary>
/// One problem found in a spec: a stable <see cref="Code"/> an agent can branch on, the message a
/// person reads, where it is (<see cref="Path"/> like <c>features[0].entities[1]</c>, 1-based
/// <see cref="Line"/>/<see cref="Column"/> when known) and, for a misspelt key or value, the
/// closest valid one.
/// </summary>
public sealed record SpecDiagnostic(
    string Code,
    string Message,
    string? Path = null,
    int? Line = null,
    int? Column = null,
    string? Suggestion = null)
{
    /// <summary>The form `apply` has always printed: <c>path (line N): message</c>, plus any suggestion.</summary>
    public override string ToString()
    {
        var hint = Suggestion is null ? string.Empty : $" Did you mean '{Suggestion}'?";
        return (Path, Line) switch
        {
            (null, _) => Message + hint,
            (_, null) => $"{Path}: {Message}{hint}",
            _ => $"{Path} (line {Line}): {Message}{hint}",
        };
    }
}

/// <summary>Stable error codes in <see cref="SpecDiagnostic.Code"/> (also used by the CLI's JSON output).</summary>
public static class SpecErrorCodes
{
    public const string YamlSyntax = "yaml-syntax";
    public const string NotAMapping = "not-a-mapping";
    public const string UnknownKey = "unknown-key";
    public const string Required = "required";
    public const string InvalidName = "invalid-name";
    public const string InvalidValue = "invalid-value";
    public const string RetiredValue = "retired-value";
    public const string WrongShape = "wrong-shape";
    public const string InvalidField = "invalid-field";
    public const string InvalidInclude = "invalid-include";
    public const string ModelInvalid = "model-invalid";

    /// <summary>A warning: the type may be the solution's own.</summary>
    public const string UnknownType = "unknown-type";

    /// <summary>A warning: the rule may be the solution's own.</summary>
    public const string UnknownRule = "unknown-rule";
}

/// <summary>Did-you-mean: the closest candidate within a small edit distance, or null.</summary>
public static class SpecSuggestions
{
    public static string? Closest(string? value, IEnumerable<string> candidates)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        string? best = null;
        var bestDistance = int.MaxValue;
        foreach (var candidate in candidates)
        {
            if (string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }

            var distance = Distance(value.ToLowerInvariant(), candidate.ToLowerInvariant());
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        var limit = Math.Max(1, Math.Min(3, value.Length / 3));
        return bestDistance <= limit ? best : null;
    }

    /// <summary>Optimal string alignment distance (Levenshtein plus adjacent swaps, so 'feilds' → 'fields' is 1).</summary>
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++)
        {
            d[i, 0] = i;
        }

        for (var j = 0; j <= b.Length; j++)
        {
            d[0, j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }
        }

        return d[a.Length, b.Length];
    }
}
