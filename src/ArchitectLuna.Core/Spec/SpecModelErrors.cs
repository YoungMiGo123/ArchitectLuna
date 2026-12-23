using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// Finds the place in the spec that a model error is about. The model has no line numbers, and the
/// checks on it also run without a spec, so this goes by the names in the message
/// (<c>entity 'Orders.Order': field 'Total' ...</c>). For a duplicate it is the last one written.
/// </summary>
public static partial class SpecModelErrors
{
    public static IReadOnlyList<SpecDiagnostic> Locate(IEnumerable<string> errors, SolutionSpec spec, SpecSource source) =>
        errors.Select(error => Locate(error, spec, source)).ToList();

    private static SpecDiagnostic Locate(string error, SolutionSpec spec, SpecSource source)
    {
        SpecDiagnostic At(object? element, params object[] steps) => source.Diagnostic(SpecErrorCodes.ModelInvalid, error, element, null, steps);

        if (error.StartsWith("route clash:", StringComparison.Ordinal))
        {
            // The last operation written by hand, because that is the one that can take a route.
            var owners = RouteOwnerPattern().Matches(error).Select(m => (Feature: m.Groups["feature"].Value, Name: m.Groups["name"].Value)).Reverse().ToList();
            return At(
                owners.Select(o => Operation(spec, o.Feature, o.Name)).FirstOrDefault(o => o is not null)
                    ?? owners.Select(o => CrudOwner(spec, o.Feature, o.Name)).FirstOrDefault(o => o is not null),
                "route");
        }

        var match = new[] { InTwoFeaturesPattern(), DuplicateOperationPattern(), DuplicateInputPattern(), ElementPattern() }
            .Select(p => p.Match(error))
            .FirstOrDefault(m => m.Success);
        if (match is null)
        {
            return At(null);
        }

        var isDuplicate = error.StartsWith("duplicate", StringComparison.Ordinal) || error.Contains("already exists") || error.Contains("more than once");
        T? Pick<T>(IEnumerable<T> items) => isDuplicate ? items.LastOrDefault() : items.FirstOrDefault();

        var features = spec.Features.Where(f => f.Name == match.Groups["feature"].Value).ToList();
        var name = match.Groups["name"].Value;
        var fieldName = FieldPattern().Match(error).Groups["field"].Value;
        var step = StepFor(error);
        if (NoOverlapPattern().Match(error) is { Success: true } overlap
            && match.Groups["kind"].Value == "entity"
            && Pick(features.SelectMany(f => f.Entities).Where(e => e.Name == name)) is { } owner)
        {
            return At(owner, "noOverlap", overlap.Groups["key"].Value);
        }

        switch (match.Groups["kind"].Value)
        {
            case "entity" when Pick(features.SelectMany(f => f.Entities).Where(e => e.Name == name)) is { } entity:
                return At((object?)Pick(entity.Fields.Where(f => f.Name == fieldName)) ?? entity, step);
            case "command" when Pick(features.SelectMany(f => f.Commands).Where(c => c.Name == name)) is { } command:
                return At((object?)Pick(command.Fields.Where(f => f.Name == fieldName)) ?? command, step);
            case "query" when Pick(features.SelectMany(f => f.Queries).Where(q => q.Name == name)) is { } query:
                var inputs = step == "returns" ? query.ResultFields ?? Array.Empty<ParamSpec>() : query.Params;
                return At((object?)Pick(inputs.Where(p => p.Name == fieldName)) ?? query, step);
            default:
                return At(Pick(features), step);
        }
    }

    /// <summary>The key a message is about, when it is about one; ignored where the spec doesn't have it.</summary>
    private static string StepFor(string error) =>
        error.Contains("must be Guid or Guid?") ? "type"
        : error.Contains(" is renamedFrom '") ? "renamedFrom"
        : error.Contains("' references '") ? "references"
        : error.Contains(": returns '") ? "returns"
        : error.Contains("Page and PageSize params") ? "params"
        : error.Contains("is not a behaviour") ? "behaviours"
        : error.Contains(": module '") ? "module"
        : error.Contains("A delete command takes no") ? "fields"
        : string.Empty;

    private static object? Operation(SolutionSpec spec, string feature, string name)
    {
        var features = spec.Features.Where(f => f.Name == feature).ToList();
        return (object?)features.SelectMany(f => f.Commands).LastOrDefault(c => c.Name == name)
            ?? features.SelectMany(f => f.Queries).LastOrDefault(q => q.Name == name);
    }

    private static EntitySpec? CrudOwner(SolutionSpec spec, string feature, string operation) =>
        spec.Features.Where(f => f.Name == feature).SelectMany(f => f.Entities).LastOrDefault(e =>
        {
            var (commands, queries) = CrudSynthesizer.SynthesizeCrud(new EntityModel { Name = e.Name });
            return commands.Any(c => c.Name == operation) || queries.Any(q => q.Name == operation);
        });

    [GeneratedRegex(@"(?<feature>\w+)\.(?<name>\w+) \([A-Z]+ /")]
    private static partial Regex RouteOwnerPattern();

    [GeneratedRegex(@"^(?<kind>entity) '(?<name>\w+)' exists in both feature '\w+' and feature '(?<feature>\w+)'")]
    private static partial Regex InTwoFeaturesPattern();

    [GeneratedRegex(@"^duplicate (?<kind>command|query) '(?<name>\w+)' in feature '(?<feature>\w+)'")]
    private static partial Regex DuplicateOperationPattern();

    [GeneratedRegex(@"^duplicate (?:field|param) '\w+' on (?<kind>command|query) '(?<feature>\w+)\.(?<name>\w+)'")]
    private static partial Regex DuplicateInputPattern();

    [GeneratedRegex(@"^(?:duplicate )?(?<kind>feature|entity|command|query)(?: name)? '(?<feature>\w+)(?:\.(?<name>\w+))?'")]
    private static partial Regex ElementPattern();

    [GeneratedRegex(@": noOverlap\.(?<key>\w+)")]
    private static partial Regex NoOverlapPattern();

    [GeneratedRegex(@"\b(?:field|param|returns) '(?<field>\w+)'")]
    private static partial Regex FieldPattern();
}
