using System.Text;
using System.Text.RegularExpressions;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// Writes a <see cref="SolutionSpec"/> as the YAML a person would write: every option spelled
/// out, fields in <c>Name: Type</c> shorthand unless they carry rules, block-style lists only, and
/// values quoted only when YAML needs it. Output is deterministic for a given spec.
/// </summary>
public static partial class SpecWriter
{
    public static string Write(SolutionSpec spec, string? headerComment = null)
    {
        var sb = new StringBuilder();
        if (headerComment is not null)
        {
            foreach (var line in headerComment.Split('\n'))
            {
                sb.Append("# ").AppendLine(line.TrimEnd());
            }
        }

        sb.AppendLine($"solution: {Scalar(spec.Solution)}");
        sb.AppendLine($"adapter: {Scalar(spec.Adapter)}");
        sb.AppendLine($"persistence: {Scalar(spec.Persistence)}");
        sb.AppendLine($"architecture: {Scalar(spec.Architecture)}");
        sb.AppendLine($"apiStyle: {Scalar(spec.ApiStyle)}");
        if (spec.ApiVersion is { } apiVersion)
        {
            sb.AppendLine($"apiVersion: {(apiVersion == 0 ? "none" : apiVersion)}");
        }

        sb.AppendLine($"framework: {Scalar(spec.Framework)}");
        sb.AppendLine($"solutionFormat: {Scalar(spec.SolutionFormat)}");
        sb.AppendLine("database:");
        sb.AppendLine($"  applyMode: {Scalar(spec.DatabaseApplyMode)}");
        if (spec.Packs.Count > 0)
        {
            sb.AppendLine("packs:");
            foreach (var pack in spec.Packs)
            {
                sb.AppendLine($"  - source: {Scalar(pack.Source)}");
                foreach (var (key, value) in new[] { ("ref", pack.Ref), ("version", pack.Version), ("feed", pack.Feed), ("path", pack.Path) })
                {
                    if (value is not null)
                    {
                        sb.AppendLine($"    {key}: {Scalar(value)}");
                    }
                }

                if (pack.Sha256 is { } sha256)
                {
                    sb.AppendLine($"    sha256: {sha256}");
                }

                if (pack.Options is { Count: > 0 } options)
                {
                    sb.AppendLine("    options:");
                    foreach (var (name, value) in options.OrderBy(o => o.Key, StringComparer.Ordinal))
                    {
                        sb.AppendLine($"      {name}: {Scalar(value)}");
                    }
                }
            }
        }

        WriteExtensions(sb, string.Empty, spec.Extensions);
        if (spec.Features.Count == 0)
        {
            sb.AppendLine("features: []");
            return sb.ToString();
        }

        sb.AppendLine();
        sb.AppendLine("features:");
        foreach (var feature in spec.Features)
        {
            if (feature.Module is not null)
            {
                sb.AppendLine($"  - module: {Scalar(feature.Module)}");
                sb.AppendLine($"    name: {Scalar(feature.Name)}");
            }
            else
            {
                sb.AppendLine($"  - name: {Scalar(feature.Name)}");
            }

            WriteExtensions(sb, "    ", feature.Extensions);
            if (feature.Entities.Count > 0)
            {
                sb.AppendLine("    entities:");
                foreach (var entity in feature.Entities)
                {
                    sb.AppendLine($"      - name: {Scalar(entity.Name)}");
                    if (entity.RenamedFrom is not null)
                    {
                        sb.AppendLine($"        renamedFrom: {Scalar(entity.RenamedFrom)}");
                    }

                    if (entity.Behaviours is not null)
                    {
                        sb.AppendLine($"        behaviours: [{string.Join(", ", entity.Behaviours)}]");
                    }

                    if (entity.NoOverlap is { } overlap)
                    {
                        sb.AppendLine($"        noOverlap: {NoOverlapText(overlap)}");
                    }

                    WriteFields(sb, "        ", "fields", entity.Fields);
                    WriteExtensions(sb, "        ", entity.Extensions);
                }
            }

            if (feature.Commands.Count > 0)
            {
                sb.AppendLine("    commands:");
                foreach (var command in feature.Commands)
                {
                    sb.AppendLine($"      - name: {Scalar(command.Name)}");
                    sb.AppendLine($"        kind: {Scalar(command.Kind)}");
                    WriteFields(sb, "        ", "fields", command.Fields);
                    WriteReturns(sb, command.Returns, command.ResultFields);
                    if (command.Collection)
                    {
                        sb.AppendLine("        collection: true");
                    }

                    if (command.Route is not null)
                    {
                        sb.AppendLine($"        route: {Scalar(command.Route)}");
                    }

                    WriteExtensions(sb, "        ", command.Extensions);
                }
            }

            if (feature.Queries.Count > 0)
            {
                sb.AppendLine("    queries:");
                foreach (var query in feature.Queries)
                {
                    sb.AppendLine($"      - name: {Scalar(query.Name)}");
                    WriteFields(sb, "        ", "params", query.Params.Select(p => new FieldSpec(p.Name, p.Type, p.Rules ?? Array.Empty<string>())).ToList());
                    WriteReturns(sb, query.Returns, query.ResultFields);
                    if (query.Paged || query.Collection)
                    {
                        sb.AppendLine($"        {(query.Paged ? "paged" : "collection")}: true");
                    }

                    if (query.Route is not null)
                    {
                        sb.AppendLine($"        route: {Scalar(query.Route)}");
                    }

                    WriteExtensions(sb, "        ", query.Extensions);
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>Pack keys (docs/plans/024-pattern-packs.md), each value written as JSON, which is YAML too.</summary>
    private static void WriteExtensions(StringBuilder sb, string indent, IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? extensions)
    {
        foreach (var (key, value) in extensions ?? new Dictionary<string, System.Text.Json.Nodes.JsonNode?>())
        {
            sb.AppendLine($"{indent}{key}: {SpecExtensions.ToText(value)}");
        }
    }

    private static void WriteReturns(StringBuilder sb, string? entity, IReadOnlyList<ParamSpec>? fields)
    {
        if (entity is not null)
        {
            sb.AppendLine($"        returns: {Scalar(entity)}");
        }

        WriteFields(sb, "        ", "returns", (fields ?? Array.Empty<ParamSpec>()).Select(p => new FieldSpec(p.Name, p.Type, p.Rules ?? Array.Empty<string>())).ToList());
    }

    private static void WriteFields(StringBuilder sb, string indent, string key, IReadOnlyList<FieldSpec> fields)
    {
        if (fields.Count == 0)
        {
            return;
        }

        sb.AppendLine($"{indent}{key}:");
        foreach (var field in fields)
        {
            if (field is { Rules.Count: 0, ReadOnly: false, References: null, Unique: false, Index: false, RenamedFrom: null, Values: null, Default: null })
            {
                sb.AppendLine($"{indent}  - {field.Name}: {Scalar(field.Type)}");
                continue;
            }

            sb.AppendLine($"{indent}  - name: {Scalar(field.Name)}");
            sb.AppendLine($"{indent}    type: {Scalar(field.Type)}");
            if (field.Values is not null)
            {
                sb.AppendLine($"{indent}    values: [{string.Join(", ", field.Values.Select(Scalar))}]");
            }

            if (field.Default is not null)
            {
                sb.AppendLine($"{indent}    default: {Scalar(field.Default)}");
            }

            if (field.ReadOnly)
            {
                sb.AppendLine($"{indent}    readOnly: true");
            }

            if (field.References is not null)
            {
                sb.AppendLine($"{indent}    references: {Scalar(field.References)}");
            }

            if (field.Unique)
            {
                sb.AppendLine($"{indent}    unique: true");
            }

            if (field.Index)
            {
                sb.AppendLine($"{indent}    index: true");
            }

            if (field.RenamedFrom is not null)
            {
                sb.AppendLine($"{indent}    renamedFrom: {Scalar(field.RenamedFrom)}");
            }

            if (field.Rules.Count > 0)
            {
                sb.AppendLine($"{indent}    rules:");
            }

            foreach (var rule in field.Rules)
            {
                sb.AppendLine($"{indent}      - {Scalar(rule)}");
            }
        }
    }

    /// <summary>A plain scalar when it is unambiguous YAML, otherwise a double-quoted one.</summary>
    private static string Scalar(string value) =>
        PlainSafe().IsMatch(value) && !value.Contains(": ") && !value.Contains(" #") && !IsYamlKeyword(value)
            ? value
            : "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static bool IsYamlKeyword(string value) =>
        value.ToLowerInvariant() is "true" or "false" or "yes" or "no" or "null" or "on" or "off" or "~";

    [GeneratedRegex(@"^[A-Za-z0-9_/(][A-Za-z0-9_ ()<>,.?/{}\[\]=-]*$")]
    private static partial Regex PlainSafe();

    /// <summary>An entity's <c>noOverlap</c> on one line: <c>{ from: StartsAt, to: EndsAt, per: MachineId }</c>.</summary>
    public static string NoOverlapText(NoOverlapSpec overlap) =>
        $"{{ from: {overlap.From}, to: {overlap.To}"
        + (overlap.Per is null ? string.Empty : $", per: {overlap.Per}")
        + (overlap.EndTaken ? ", endTaken: true" : string.Empty)
        + " }";
}
