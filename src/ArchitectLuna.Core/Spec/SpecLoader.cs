using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Core.Spec;

/// <summary>Outcome of <see cref="SpecLoader.Load"/>: the spec, or every error found (never both).</summary>
public sealed record SpecLoadResult(SolutionSpec? Spec, IReadOnlyList<string> Errors)
{
    public bool Success => Spec is not null && Errors.Count == 0;
}

/// <summary>
/// Reads a spec file (docs/plans/007-spec-file-apply.md) into a <see cref="SolutionSpec"/>.
/// Walks the YAML node tree instead of deserializing into types so it can accept field shorthand
/// (<c>- CustomerId: Guid</c>, <c>- "CustomerId:Guid"</c>) next to the long form, reject unknown
/// keys (a typo must never pass silently), and report every problem at once with its line number
/// and path, e.g. <c>features[0].entities[1].fields[2] (line 14): ...</c>.
/// </summary>
public static partial class SpecLoader
{
    private static readonly string[] RootKeys = { "solution", "adapter", "persistence", "architecture", "apiStyle", "framework", "solutionFormat", "database", "features" };
    private static readonly string[] DatabaseKeys = { "applyMode" };
    private static readonly string[] FeatureKeys = { "name", "entities", "commands", "queries" };
    private static readonly string[] EntityKeys = { "name", "fields" };
    private static readonly string[] FieldKeys = { "name", "type", "rules" };
    private static readonly string[] CommandKeys = { "name", "kind", "fields", "route" };
    private static readonly string[] QueryKeys = { "name", "params", "route" };
    private static readonly string[] ParamKeys = { "name", "type" };

    public static SpecLoadResult LoadFile(string path, SpecVocabulary vocabulary) =>
        Load(File.ReadAllText(path), vocabulary);

    public static SpecLoadResult Load(string yaml, SpecVocabulary vocabulary)
    {
        var errors = new List<string>();
        var stream = new YamlStream();
        try
        {
            stream.Load(new StringReader(yaml));
        }
        catch (YamlException ex)
        {
            return new SpecLoadResult(null, new[] { $"line {ex.Start.Line}: not valid YAML: {ex.InnerException?.Message ?? ex.Message}" });
        }
        catch (ArgumentException ex)
        {
            // YamlDotNet reports a repeated key in one mapping this way.
            return new SpecLoadResult(null, new[] { $"not valid YAML: {ex.Message}" });
        }

        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
        {
            return new SpecLoadResult(null, new[] { "the spec must be a YAML mapping with at least a 'solution' key." });
        }

        var reader = new Reader(errors);
        reader.CheckKeys(root, "spec", RootKeys);

        var solution = reader.RequiredIdentifier(root, "solution", "spec") ?? string.Empty;
        var adapter = reader.Option(root, "adapter", "spec", vocabulary.Adapter);
        var persistence = reader.Option(root, "persistence", "spec", vocabulary.Persistence);
        var architecture = reader.Option(root, "architecture", "spec", SpecVocabulary.Architecture);
        var apiStyle = reader.Option(root, "apiStyle", "spec", SpecVocabulary.ApiStyle);
        var framework = reader.Option(root, "framework", "spec", vocabulary.Framework);
        var solutionFormat = reader.Option(root, "solutionFormat", "spec", vocabulary.SolutionFormat);

        var applyMode = SpecVocabulary.DatabaseApplyMode.Default;
        if (reader.Child(root, "database") is { } databaseNode)
        {
            if (reader.AsMapping(databaseNode, "database") is { } database)
            {
                reader.CheckKeys(database, "database", DatabaseKeys);
                applyMode = reader.Option(database, "applyMode", "database", SpecVocabulary.DatabaseApplyMode);
            }
        }

        var features = new List<FeatureSpec>();
        if (reader.Child(root, "features") is { } featuresNode && reader.AsSequence(featuresNode, "features") is { } featureItems)
        {
            for (var i = 0; i < featureItems.Children.Count; i++)
            {
                if (ReadFeature(reader, featureItems.Children[i], $"features[{i}]") is { } feature)
                {
                    features.Add(feature);
                }
            }
        }

        if (errors.Count > 0)
        {
            return new SpecLoadResult(null, errors);
        }

        return new SpecLoadResult(
            new SolutionSpec(solution, adapter, persistence, architecture, apiStyle, framework, solutionFormat, applyMode, features),
            Array.Empty<string>());
    }

    private static FeatureSpec? ReadFeature(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, FeatureKeys);
        var name = reader.RequiredIdentifier(map, "name", path);
        var entities = reader.Items(map, "entities", path, (n, p) => ReadEntity(reader, n, p));
        var commands = reader.Items(map, "commands", path, (n, p) => ReadCommand(reader, n, p));
        var queries = reader.Items(map, "queries", path, (n, p) => ReadQuery(reader, n, p));
        return name is null ? null : new FeatureSpec(name, entities, commands, queries);
    }

    private static EntitySpec? ReadEntity(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, EntityKeys);
        var name = reader.RequiredIdentifier(map, "name", path);
        var fields = reader.Items(map, "fields", path, (n, p) => ReadField(reader, n, p, allowRules: true));
        return name is null ? null : new EntitySpec(name, fields);
    }

    private static CommandSpec? ReadCommand(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, CommandKeys);
        var name = reader.RequiredIdentifier(map, "name", path);
        var kind = reader.Option(map, "kind", path, new SpecOption(SpecVocabulary.CommandKinds, "create"));
        var fields = reader.Items(map, "fields", path, (n, p) => ReadField(reader, n, p, allowRules: true));
        var route = reader.OptionalString(map, "route", path);
        return name is null ? null : new CommandSpec(name, kind, fields, route);
    }

    private static QuerySpec? ReadQuery(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, QueryKeys);
        var name = reader.RequiredIdentifier(map, "name", path);
        var parameters = reader.Items(map, "params", path, (n, p) =>
            ReadField(reader, n, p, allowRules: false) is { } f ? new ParamSpec(f.Name, f.Type) : null);
        var route = reader.OptionalString(map, "route", path);
        return name is null ? null : new QuerySpec(name, parameters, route);
    }

    /// <summary>
    /// A field (or query param) in any of three forms: <c>- Name: Type</c> (one-key mapping),
    /// <c>- "Name:Type"</c> (the CLI's <c>--field</c> syntax), or the long form
    /// <c>- { name: Name, type: Type, rules: [...] }</c>.
    /// </summary>
    private static FieldSpec? ReadField(Reader reader, YamlNode node, string path, bool allowRules)
    {
        switch (node)
        {
            case YamlScalarNode scalar:
            {
                var parts = (scalar.Value ?? string.Empty).Split(':', 2);
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                {
                    reader.Error(node, path, $"expected 'Name: Type' or 'Name:Type', got '{scalar.Value}'.");
                    return null;
                }

                return reader.CheckIdentifier(node, path, parts[0].Trim())
                    ? new FieldSpec(parts[0].Trim(), parts[1].Trim(), Array.Empty<string>())
                    : null;
            }

            case YamlMappingNode map when map.Children.Count == 1
                && map.Children.Keys.Single() is YamlScalarNode key
                && !FieldKeys.Contains(key.Value):
            {
                // Shorthand: "- CustomerId: Guid".
                var name = key.Value ?? string.Empty;
                if (map.Children.Values.Single() is not YamlScalarNode { Value: { Length: > 0 } type })
                {
                    reader.Error(node, path, $"the type of field '{name}' must be a plain value, e.g. '{name}: string'.");
                    return null;
                }

                return reader.CheckIdentifier(node, path, name) ? new FieldSpec(name, type.Trim(), Array.Empty<string>()) : null;
            }

            case YamlMappingNode map:
            {
                reader.CheckKeys(map, path, allowRules ? FieldKeys : ParamKeys);
                var name = reader.RequiredIdentifier(map, "name", path);
                var type = reader.RequiredString(map, "type", path);
                var rules = allowRules ? reader.StringList(map, "rules", path) : Array.Empty<string>();
                return name is null || type is null ? null : new FieldSpec(name, type, rules);
            }

            default:
                reader.Error(node, path, "expected a field: 'Name: Type' or a mapping with name/type.");
                return null;
        }
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex IdentifierPattern();

    /// <summary>Small helper that turns node lookups into values plus path-and-line errors.</summary>
    private sealed class Reader(List<string> errors)
    {
        public void Error(YamlNode node, string path, string message) =>
            errors.Add($"{path} (line {node.Start.Line}): {message}");

        public void CheckKeys(YamlMappingNode map, string path, string[] allowed)
        {
            foreach (var key in map.Children.Keys)
            {
                var name = (key as YamlScalarNode)?.Value;
                if (name is null || !allowed.Contains(name, StringComparer.Ordinal))
                {
                    Error(key, path, $"unknown key '{name}'. Allowed keys: {string.Join(", ", allowed)}.");
                }
            }
        }

        public YamlNode? Child(YamlMappingNode map, string key)
        {
            var match = map.Children.FirstOrDefault(kv => (kv.Key as YamlScalarNode)?.Value == key);
            return match.Value is YamlScalarNode { Value: null or "" } && match.Value.Tag.IsEmpty ? null : match.Value;
        }

        public YamlMappingNode? AsMapping(YamlNode node, string path)
        {
            if (node is YamlMappingNode map)
            {
                return map;
            }

            Error(node, path, "expected a mapping (key: value pairs).");
            return null;
        }

        public YamlSequenceNode? AsSequence(YamlNode node, string path)
        {
            if (node is YamlSequenceNode sequence)
            {
                return sequence;
            }

            Error(node, path, "expected a list (items starting with '-').");
            return null;
        }

        public List<T> Items<T>(YamlMappingNode map, string key, string path, Func<YamlNode, string, T?> read)
            where T : class
        {
            var result = new List<T>();
            if (Child(map, key) is not { } node || AsSequence(node, $"{path}.{key}") is not { } sequence)
            {
                return result;
            }

            for (var i = 0; i < sequence.Children.Count; i++)
            {
                if (read(sequence.Children[i], $"{path}.{key}[{i}]") is { } item)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        public string? OptionalString(YamlMappingNode map, string key, string path)
        {
            if (Child(map, key) is not { } node)
            {
                return null;
            }

            if (node is YamlScalarNode { Value: { Length: > 0 } value })
            {
                return value.Trim();
            }

            Error(node, $"{path}.{key}", "expected a plain value.");
            return null;
        }

        public string? RequiredString(YamlMappingNode map, string key, string path)
        {
            if (Child(map, key) is null)
            {
                Error(map, path, $"'{key}' is required.");
                return null;
            }

            return OptionalString(map, key, path);
        }

        public string? RequiredIdentifier(YamlMappingNode map, string key, string path)
        {
            var value = RequiredString(map, key, path);
            return value is not null && CheckIdentifier(Child(map, key)!, $"{path}.{key}", value) ? value : null;
        }

        public bool CheckIdentifier(YamlNode node, string path, string value)
        {
            if (IdentifierPattern().IsMatch(value))
            {
                return true;
            }

            Error(node, path, $"'{value}' is not a valid C# name (letters, digits and '_', not starting with a digit).");
            return false;
        }

        public string Option(YamlMappingNode map, string key, string path, SpecOption option)
        {
            var value = OptionalString(map, key, path);
            if (value is null)
            {
                return option.Default;
            }

            if (option.Allowed.Contains(value, StringComparer.Ordinal))
            {
                return value;
            }

            Error(
                Child(map, key)!,
                $"{path}.{key}",
                option.Retired is not null && option.Retired.TryGetValue(value, out var replacement)
                    ? replacement
                    : $"unknown value '{value}'. Valid values: {string.Join(", ", option.Allowed)}.");
            return option.Default;
        }

        public IReadOnlyList<string> StringList(YamlMappingNode map, string key, string path)
        {
            var result = new List<string>();
            if (Child(map, key) is not { } node)
            {
                return result;
            }

            if (node is YamlScalarNode { Value: { Length: > 0 } single })
            {
                result.Add(single.Trim());
                return result;
            }

            if (AsSequence(node, $"{path}.{key}") is not { } sequence)
            {
                return result;
            }

            for (var i = 0; i < sequence.Children.Count; i++)
            {
                if (sequence.Children[i] is YamlScalarNode { Value: { Length: > 0 } value })
                {
                    result.Add(value.Trim());
                }
                else
                {
                    Error(sequence.Children[i], $"{path}.{key}[{i}]", "expected a rule expression such as 'GreaterThan(0)'.");
                }
            }

            return result;
        }
    }
}
