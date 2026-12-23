using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Core.Spec;

/// <summary>Outcome of <see cref="SpecLoader.Load"/>: the spec, or every problem found (never both).</summary>
public sealed record SpecLoadResult(SolutionSpec? Spec, IReadOnlyList<SpecDiagnostic> Diagnostics)
{
    /// <summary>Where the spec's elements were written, for checks made after loading.</summary>
    public SpecSource Source { get; init; } = new();

    public bool Success => Spec is not null && Diagnostics.Count == 0;

    /// <summary>The diagnostics as the one-line messages `apply` prints.</summary>
    public IReadOnlyList<string> Errors => Diagnostics.Select(d => d.ToString()).ToList();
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
    // Allowed keys come from SpecDefinition, the same definition the JSON Schema is built from.
    private static readonly string[] RootKeys = SpecDefinition.Names(SpecDefinition.Root);
    private static readonly string[] DatabaseKeys = SpecDefinition.Names(SpecDefinition.Database);
    private static readonly string[] FeatureKeys = SpecDefinition.Names(SpecDefinition.Feature);
    private static readonly string[] EntityKeys = SpecDefinition.Names(SpecDefinition.Entity);
    private static readonly string[] NoOverlapKeys = SpecDefinition.Names(SpecDefinition.NoOverlap);
    private static readonly string[] FieldKeys = SpecDefinition.Names(SpecDefinition.Field);
    private static readonly string[] EntityFieldKeys = SpecDefinition.Names(SpecDefinition.EntityField);
    private static readonly string[] CommandKeys = SpecDefinition.Names(SpecDefinition.Command);
    private static readonly string[] QueryKeys = SpecDefinition.Names(SpecDefinition.Query);
    private static readonly string[] ParamKeys = SpecDefinition.Names(SpecDefinition.Param);
    private static readonly string[] ResultFieldKeys = SpecDefinition.Names(SpecDefinition.ResultField);
    private static readonly string[] PackKeys = SpecDefinition.Names(SpecDefinition.Pack);

    public static SpecLoadResult LoadFile(string path, SpecVocabulary vocabulary) =>
        Load(File.ReadAllText(path), vocabulary, Path.GetDirectoryName(Path.GetFullPath(path)));

    /// <summary>
    /// Reads one feature file (what <c>include:</c> points at) on its own. Null when the text isn't one:
    /// a feature file has a <c>name</c> and no <c>solution</c>.
    /// </summary>
    public static (FeatureSpec? Feature, IReadOnlyList<SpecDiagnostic> Diagnostics, SpecSource Source)? LoadFeature(string yaml, string fileName)
    {
        var errors = new List<SpecDiagnostic>();
        if (Parse(yaml, fileName, errors) is not YamlMappingNode map
            || !map.Children.ContainsKey(new YamlScalarNode("name"))
            || map.Children.ContainsKey(new YamlScalarNode("solution")))
        {
            return null;
        }

        var source = new SpecSource();
        var feature = ReadFeature(new Reader(errors, source), map, fileName);
        return (errors.Count == 0 ? feature : null, errors, source);
    }

    /// <param name="baseDirectory">
    /// Folder that <c>include:</c> entries are relative to (the root spec's folder). Null means the
    /// spec came from a string and may not include other files.
    /// </param>
    public static SpecLoadResult Load(string yaml, SpecVocabulary vocabulary, string? baseDirectory = null)
    {
        var errors = new List<SpecDiagnostic>();
        var parsed = Parse(yaml, null, errors);
        if (errors.Count > 0)
        {
            return new SpecLoadResult(null, errors);
        }

        if (parsed is not YamlMappingNode root)
        {
            return new SpecLoadResult(null, new[] { new SpecDiagnostic(SpecErrorCodes.NotAMapping, "the spec must be a YAML mapping with at least a 'solution' key.") });
        }

        var source = new SpecSource();
        var reader = new Reader(errors, source);
        reader.CheckKeys(root, "spec", RootKeys, packKeys: true);

        var solution = reader.RequiredIdentifier(root, "solution", "spec") ?? string.Empty;
        var adapter = reader.Option(root, "adapter", "spec", vocabulary.Adapter);
        var persistence = reader.Option(root, "persistence", "spec", vocabulary.Persistence);
        var architecture = reader.Option(root, "architecture", "spec", SpecVocabulary.Architecture);
        var apiStyle = reader.Option(root, "apiStyle", "spec", SpecVocabulary.ApiStyle);
        var apiVersion = reader.ApiVersion(root);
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

        if (reader.Child(root, "include") is { } includeNode)
        {
            var entries = reader.StringList(root, "include", "spec", "a file or folder path such as 'features'");
            if (baseDirectory is null)
            {
                reader.Error(includeNode, "spec.include", SpecErrorCodes.InvalidInclude, "'include' needs the spec to be loaded from a file.");
            }
            else
            {
                foreach (var file in ResolveIncludes(entries, baseDirectory, includeNode, reader))
                {
                    if (ReadIncludedFeature(file, baseDirectory, errors, source) is { } feature)
                    {
                        features.Add(feature);
                    }
                }
            }
        }

        var extensions = reader.Extensions(root, "spec", SpecLevel.Solution, solution);
        var packs = reader.Child(root, "packs") is { } packsNode && reader.AsSequence(packsNode, "spec.packs") is { } packItems
            ? packItems.Children.Select((node, i) => ReadPack(reader, node, $"packs[{i}]")).OfType<PackSpec>().ToList()
            : new List<PackSpec>();

        if (errors.Count > 0)
        {
            return new SpecLoadResult(null, errors);
        }

        return new SpecLoadResult(
            new SolutionSpec(solution, adapter, persistence, architecture, apiStyle, framework, solutionFormat, applyMode, features) { ApiVersion = apiVersion, Packs = packs, Extensions = extensions, ExtensionUses = source.ExtensionUses.ToList() },
            Array.Empty<SpecDiagnostic>())
        {
            Source = source,
        };
    }

    /// <summary>The document's root node; null when it is empty or not YAML (the latter adds an error).</summary>
    private static YamlNode? Parse(string yaml, string? file, List<SpecDiagnostic> errors)
    {
        var stream = new YamlStream();
        try
        {
            stream.Load(new StringReader(yaml));
        }
        catch (YamlException ex)
        {
            var message = $"not valid YAML: {ex.InnerException?.Message ?? ex.Message}";
            errors.Add(new SpecDiagnostic(SpecErrorCodes.YamlSyntax, file is null ? $"line {ex.Start.Line}: {message}" : message, file, (int)ex.Start.Line, (int)ex.Start.Column));
            return null;
        }
        catch (ArgumentException ex)
        {
            // YamlDotNet reports a repeated key in one mapping this way.
            errors.Add(new SpecDiagnostic(SpecErrorCodes.YamlSyntax, $"not valid YAML: {ex.Message}", file));
            return null;
        }

        return stream.Documents.Count == 0 ? null : stream.Documents[0].RootNode;
    }

    /// <summary>
    /// Every file an <c>include:</c> list names: a file as is, a folder as every *.yaml/*.yml file
    /// beneath it. Sorted by path within a folder, entries in the order written, no duplicates.
    /// Entries must stay inside the spec's folder: specs are also applied by agents through the MCP
    /// server, whose workspace guard only checks the root spec's own path.
    /// </summary>
    private static List<string> ResolveIncludes(IReadOnlyList<string> entries, string baseDirectory, YamlNode node, Reader reader)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory)) + Path.DirectorySeparatorChar;
        var files = new List<string>();
        foreach (var entry in entries)
        {
            var full = Path.GetFullPath(Path.Combine(baseDirectory, entry));
            if (!(full + Path.DirectorySeparatorChar).StartsWith(root, StringComparison.Ordinal))
            {
                reader.Error(node, "spec.include", SpecErrorCodes.InvalidInclude, $"'{entry}' is outside the spec's folder. Included files must be inside it.");
            }
            else if (File.Exists(full))
            {
                files.Add(full);
            }
            else if (Directory.Exists(full))
            {
                files.AddRange(Directory.EnumerateFiles(full, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f.Replace('\\', '/'), StringComparer.Ordinal));
            }
            else
            {
                reader.Error(node, "spec.include", SpecErrorCodes.InvalidInclude, $"'{entry}' is neither a file nor a folder (paths are relative to the spec's folder).");
            }
        }

        return files.Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>An included file holds one feature: the same keys as an entry under <c>features:</c>.</summary>
    private static FeatureSpec? ReadIncludedFeature(string file, string baseDirectory, List<SpecDiagnostic> errors, SpecSource source)
    {
        var relative = Path.GetRelativePath(baseDirectory, file).Replace('\\', '/');
        var before = errors.Count;
        var node = Parse(File.ReadAllText(file), relative, errors);
        if (node is null)
        {
            if (errors.Count == before)
            {
                errors.Add(new SpecDiagnostic(SpecErrorCodes.NotAMapping, "the file is empty.", relative));
            }

            return null;
        }

        return ReadFeature(new Reader(errors, source), node, relative);
    }

    private static FeatureSpec? ReadFeature(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, FeatureKeys, packKeys: true);
        var module = reader.Child(map, "module") is null ? null : reader.RequiredIdentifier(map, "module", path);
        var name = reader.RequiredIdentifier(map, "name", path);
        var entities = reader.Items(map, "entities", path, (n, p) => ReadEntity(reader, n, p));
        var commands = reader.Items(map, "commands", path, (n, p) => ReadCommand(reader, n, p));
        var queries = reader.Items(map, "queries", path, (n, p) => ReadQuery(reader, n, p));
        if (name is null)
        {
            return null;
        }

        var feature = new FeatureSpec(name, entities, commands, queries, module) { Extensions = reader.Extensions(map, path, SpecLevel.Feature, name) };
        reader.Source.Add(feature, path, node);
        return feature;
    }

    private static EntitySpec? ReadEntity(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, EntityKeys, packKeys: true);
        var name = reader.RequiredIdentifier(map, "name", path);
        var fields = reader.Items(map, "fields", path, (n, p) => ReadField(reader, n, p, EntityFieldKeys));
        List<string>? behaviours = null;
        if (reader.Child(map, "behaviours") is { } listed)
        {
            behaviours = reader.StringList(map, "behaviours", path, "a behaviour such as 'audit'").ToList();
            foreach (var unknown in behaviours.Where(b => !Model.EntityBehaviours.Names.Contains(b)))
            {
                reader.Error(listed, $"{path}.behaviours", SpecErrorCodes.InvalidValue, $"'{unknown}' is not a behaviour. Allowed: {string.Join(", ", Model.EntityBehaviours.Names)}.");
            }
        }

        var renamedFrom = reader.Child(map, "renamedFrom") is not null ? reader.RequiredIdentifier(map, "renamedFrom", path) : null;
        NoOverlapSpec? noOverlap = null;
        if (reader.Child(map, "noOverlap") is { } overlapNode && reader.AsMapping(overlapNode, $"{path}.noOverlap") is { } overlap)
        {
            var overlapPath = $"{path}.noOverlap";
            reader.CheckKeys(overlap, overlapPath, NoOverlapKeys);
            var from = reader.RequiredIdentifier(overlap, "from", overlapPath);
            var to = reader.RequiredIdentifier(overlap, "to", overlapPath);
            var per = reader.Child(overlap, "per") is null ? null : reader.RequiredIdentifier(overlap, "per", overlapPath);
            var endTaken = reader.Flag(overlap, "endTaken", overlapPath);
            noOverlap = from is null || to is null ? null : new NoOverlapSpec(from, to, per, endTaken);
        }

        return name is null ? null : new EntitySpec(name, fields, behaviours, renamedFrom, noOverlap) { Extensions = reader.Extensions(map, path, SpecLevel.Entity, name) };
    }

    private static CommandSpec? ReadCommand(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, CommandKeys, packKeys: true);
        var name = reader.RequiredIdentifier(map, "name", path);
        var kind = reader.Option(map, "kind", path, new SpecOption(SpecVocabulary.CommandKinds, "create"));
        var fields = reader.Items(map, "fields", path, (n, p) => ReadField(reader, n, p, FieldKeys));
        var (returns, resultFields) = ReadReturns(reader, map, path);
        var collection = reader.Flag(map, "collection", path);
        var route = reader.OptionalString(map, "route", path);
        return name is null ? null : new CommandSpec(name, kind, fields, route, returns, resultFields, collection) { Extensions = reader.Extensions(map, path, SpecLevel.Command, name) };
    }

    /// <summary>What an operation returns: an entity's name, or a list of fields. Both null when it doesn't say.</summary>
    private static (string? Entity, List<ParamSpec>? Fields) ReadReturns(Reader reader, YamlMappingNode map, string path)
    {
        if (reader.Child(map, "returns") is not { } node)
        {
            return (null, null);
        }

        if (node is YamlScalarNode)
        {
            return (reader.RequiredIdentifier(map, "returns", path), null);
        }

        if (node is YamlSequenceNode { Children.Count: 0 })
        {
            reader.Error(node, $"{path}.returns", SpecErrorCodes.InvalidValue, "name an entity, or list at least one field.");
        }

        if (node is YamlMappingNode)
        {
            // returns: { fields: [...] } is an easy guess; the fields go straight under returns.
            reader.Error(node, $"{path}.returns", SpecErrorCodes.WrongShape, "name an entity (returns: Invoice), or list the fields directly: returns: [Number: string, Total: decimal].");
            return (null, null);
        }

        return (null, reader.Items(map, "returns", path, (n, p) =>
            ReadField(reader, n, p, ResultFieldKeys) is { } f ? new ParamSpec(f.Name, f.Type) : null));
    }

    private static QuerySpec? ReadQuery(Reader reader, YamlNode node, string path)
    {
        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, QueryKeys, packKeys: true);
        var name = reader.RequiredIdentifier(map, "name", path);
        var parameters = reader.Items(map, "params", path, (n, p) =>
            ReadField(reader, n, p, ParamKeys) is { } f ? new ParamSpec(f.Name, f.Type, f.Rules) : null);
        var (returns, resultFields) = ReadReturns(reader, map, path);
        var collection = reader.Flag(map, "collection", path);
        var paged = reader.Flag(map, "paged", path);
        var route = reader.OptionalString(map, "route", path);
        return name is null ? null : new QuerySpec(name, parameters, route, returns, resultFields, collection, paged) { Extensions = reader.Extensions(map, path, SpecLevel.Query, name) };
    }

    /// <summary>
    /// A field (or query param) in any of three forms: <c>- Name: Type</c> (one-key mapping),
    /// <c>- "Name:Type"</c> (the CLI's <c>--field</c> syntax), or the long form
    /// <c>- { name: Name, type: Type, rules: [...] }</c>.
    /// </summary>
    private static FieldSpec? ReadField(Reader reader, YamlNode node, string path, string[] keys)
    {
        switch (node)
        {
            case YamlScalarNode scalar:
            {
                var parts = (scalar.Value ?? string.Empty).Split(':', 2);
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                {
                    reader.Error(node, path, SpecErrorCodes.InvalidField, $"expected 'Name: Type' or 'Name:Type', got '{scalar.Value}'.");
                    return null;
                }

                return reader.CheckIdentifier(node, path, parts[0].Trim())
                    ? new FieldSpec(parts[0].Trim(), parts[1].Trim(), Array.Empty<string>())
                    : null;
            }

            case YamlMappingNode map when map.Children.Count == 1
                && map.Children.Keys.Single() is YamlScalarNode key
                && !EntityFieldKeys.Contains(key.Value):
            {
                // Shorthand: "- CustomerId: Guid".
                var name = key.Value ?? string.Empty;
                if (map.Children.Values.Single() is not YamlScalarNode { Value: { Length: > 0 } type })
                {
                    reader.Error(node, path, SpecErrorCodes.InvalidField, $"the type of field '{name}' must be a plain value, e.g. '{name}: string'.");
                    return null;
                }

                return reader.CheckIdentifier(node, path, name) ? new FieldSpec(name, type.Trim(), Array.Empty<string>()) : null;
            }

            case YamlMappingNode map:
            {
                reader.CheckKeys(map, path, keys);
                var name = reader.RequiredIdentifier(map, "name", path);
                var type = reader.RequiredString(map, "type", path);
                var rules = keys.Contains("rules") ? reader.StringList(map, "rules", path, check: reader.Rule) : Array.Empty<string>();
                var readOnly = keys.Contains("readOnly") && reader.Flag(map, "readOnly", path);
                var references = keys.Contains("references") && reader.Child(map, "references") is not null ? reader.RequiredIdentifier(map, "references", path) : null;
                var unique = keys.Contains("unique") && reader.Flag(map, "unique", path);
                var index = keys.Contains("index") && reader.Flag(map, "index", path);
                var renamedFrom = keys.Contains("renamedFrom") && reader.Child(map, "renamedFrom") is not null ? reader.RequiredIdentifier(map, "renamedFrom", path) : null;
                var values = keys.Contains("values") && reader.Child(map, "values") is not null ? reader.StringList(map, "values", path, "a name such as Available") : null;
                var defaultValue = keys.Contains("default") ? reader.OptionalString(map, "default", path) : null;
                if (string.IsNullOrEmpty(defaultValue) && map.Children.FirstOrDefault(kv => (kv.Key as YamlScalarNode)?.Value == "default").Value is YamlScalarNode empty)
                {
                    reader.Error(empty, $"{path}.default", SpecErrorCodes.InvalidValue, "default is empty; give it a value or leave it out.");
                }

                return name is null || type is null ? null : new FieldSpec(name, type, rules, readOnly, references, unique, values, defaultValue, renamedFrom, index);
            }

            default:
                reader.Error(node, path, SpecErrorCodes.InvalidField, "expected a field: 'Name: Type' or a mapping with name/type.");
                return null;
        }
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex IdentifierPattern();

    /// <summary>A <c>packs:</c> entry: a source string (shorthand) or a mapping with source, sha256, options, ref, version, feed and path.</summary>
    private static PackSpec? ReadPack(Reader reader, YamlNode node, string path)
    {
        if (node is YamlScalarNode { Value: { Length: > 0 } shorthand })
        {
            return new PackSpec(shorthand.Trim());
        }

        if (reader.AsMapping(node, path) is not { } map)
        {
            return null;
        }

        reader.CheckKeys(map, path, PackKeys);
        var source = reader.RequiredString(map, "source", path);
        var sha256 = reader.OptionalString(map, "sha256", path);
        if (sha256 is not null && !Sha256Pattern().IsMatch(sha256))
        {
            reader.Error(reader.Child(map, "sha256")!, $"{path}.sha256", SpecErrorCodes.InvalidValue, $"'{sha256}' should be a SHA-256: 64 hexadecimal digits, as 'architect-luna packs pack' prints it.");
            sha256 = null;
        }

        Dictionary<string, string>? options = null;
        if (reader.Child(map, "options") is { } optionsNode && reader.AsMapping(optionsNode, $"{path}.options") is { } optionsMap)
        {
            options = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (key, value) in optionsMap.Children)
            {
                if (key is YamlScalarNode { Value: { } name } && value is YamlScalarNode { Value: { } text })
                {
                    options[name] = text;
                }
                else
                {
                    reader.Error(value, $"{path}.options", SpecErrorCodes.WrongShape, "each option is 'name: value' with a plain value.");
                }
            }
        }

        return source is null ? null : new PackSpec(source, sha256?.ToLowerInvariant(), options)
        {
            Ref = reader.OptionalString(map, "ref", path),
            Version = reader.OptionalString(map, "version", path),
            Feed = reader.OptionalString(map, "feed", path),
            Path = reader.OptionalString(map, "path", path),
        };
    }

    [GeneratedRegex("^[0-9a-fA-F]{64}$")]
    private static partial Regex Sha256Pattern();

    /// <summary>Small helper that turns node lookups into values plus path-and-line errors.</summary>
    private sealed class Reader(List<SpecDiagnostic> errors, SpecSource source)
    {
        public SpecSource Source => source;

        public void Error(YamlNode node, string path, string code, string message, string? suggestion = null) =>
            errors.Add(new SpecDiagnostic(code, message, path, (int)node.Start.Line, (int)node.Start.Column, suggestion));

        public void CheckKeys(YamlMappingNode map, string path, string[] allowed, bool packKeys = false)
        {
            foreach (var key in map.Children.Keys)
            {
                var name = (key as YamlScalarNode)?.Value;
                if (packKeys && SpecExtensions.IsPackKey(name))
                {
                    continue; // a pack's key: checked against the pack's schema once the packs are loaded
                }

                if (name is null || !allowed.Contains(name, StringComparer.Ordinal))
                {
                    var where = SpecExtensions.IsPackKey(name) ? " Pack keys (like this one) go on the solution, a feature, an entity, a command or a query." : string.Empty;
                    Error(key, path, SpecErrorCodes.UnknownKey, $"unknown key '{name}'. Allowed keys: {string.Join(", ", allowed)}.{where}", SpecSuggestions.Closest(name, allowed));
                }
            }
        }

        /// <summary>The pack keys of <paramref name="map"/> as JSON (null for none), each recorded with where it was written.</summary>
        public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions(YamlMappingNode map, string path, SpecLevel level, string? owner)
        {
            Dictionary<string, System.Text.Json.Nodes.JsonNode?>? result = null;
            foreach (var (key, value) in map.Children)
            {
                if ((key as YamlScalarNode)?.Value is not { } name || !SpecExtensions.IsPackKey(name))
                {
                    continue;
                }

                var positions = new Dictionary<string, (int Line, int Column)>(StringComparer.Ordinal);
                var json = SpecExtensions.ToJson(value, positions);
                (result ??= new Dictionary<string, System.Text.Json.Nodes.JsonNode?>(StringComparer.Ordinal))[name] = json;
                source.ExtensionUses.Add(new SpecExtensionUse(level, path == "spec" ? string.Empty : path, owner ?? string.Empty, name, json, (int)key.Start.Line, (int)key.Start.Column, positions));
            }

            return result;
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

            Error(node, path, SpecErrorCodes.WrongShape, "expected a mapping (key: value pairs).");
            return null;
        }

        public YamlSequenceNode? AsSequence(YamlNode node, string path)
        {
            if (node is YamlSequenceNode sequence)
            {
                return sequence;
            }

            Error(node, path, SpecErrorCodes.WrongShape, "expected a list (items starting with '-').");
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
                    source.Add(item, $"{path}.{key}[{i}]", sequence.Children[i]);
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

            Error(node, $"{path}.{key}", SpecErrorCodes.WrongShape, "expected a plain value.");
            return null;
        }

        public bool Flag(YamlMappingNode map, string key, string path)
        {
            var value = OptionalString(map, key, path);
            if (value is null or "true" or "false")
            {
                return value == "true";
            }

            Error(Child(map, key)!, $"{path}.{key}", SpecErrorCodes.InvalidValue, $"'{value}' should be true or false.");
            return false;
        }

        /// <summary><c>apiVersion</c>: a whole number from 1, 0 for <c>none</c>, null when it isn't there.</summary>
        public int? ApiVersion(YamlMappingNode root)
        {
            var value = OptionalString(root, "apiVersion", "spec");
            if (value is null or "none")
            {
                return value is null ? null : 0;
            }

            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version) && version > 0)
            {
                return version;
            }

            Error(Child(root, "apiVersion")!, "spec.apiVersion", SpecErrorCodes.InvalidValue, $"'{value}' should be a whole number such as 1, or none.");
            return null;
        }

        public string? RequiredString(YamlMappingNode map, string key, string path)
        {
            if (Child(map, key) is null)
            {
                Error(map, path, SpecErrorCodes.Required, $"'{key}' is required.");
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

            Error(node, path, SpecErrorCodes.InvalidName, $"'{value}' is not a valid C# name (letters, digits and '_', not starting with a digit).");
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

            if (option.Retired is not null && option.Retired.TryGetValue(value, out var replacement))
            {
                Error(Child(map, key)!, $"{path}.{key}", SpecErrorCodes.RetiredValue, replacement);
            }
            else
            {
                Error(
                    Child(map, key)!,
                    $"{path}.{key}",
                    SpecErrorCodes.InvalidValue,
                    $"unknown value '{value}'. Valid values: {string.Join(", ", option.Allowed)}.",
                    SpecSuggestions.Closest(value, option.Allowed));
            }
            return option.Default;
        }

        public IReadOnlyList<string> StringList(YamlMappingNode map, string key, string path, string expected = "a rule expression such as 'GreaterThan(0)'", Func<YamlNode, string, string, string?>? check = null)
        {
            var result = new List<string>();
            if (Child(map, key) is not { } node)
            {
                return result;
            }

            if (node is YamlScalarNode { Value: { Length: > 0 } single })
            {
                if ((check is null ? single.Trim() : check(node, $"{path}.{key}", single.Trim())) is { } checkedSingle)
                {
                    result.Add(checkedSingle);
                }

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
                    if (value.Count(c => c == '(') != value.Count(c => c == ')'))
                    {
                        // [InclusiveBetween(5, 240)] is a YAML flow list of two items; caught here
                        // instead of as a compile error in the generated validator.
                        Error(sequence.Children[i], $"{path}.{key}[{i}]", SpecErrorCodes.InvalidValue, $"'{value.Trim()}' has unbalanced parentheses. A rule containing a comma must be quoted: [\"InclusiveBetween(5, 240)\"].");
                        continue;
                    }

                    if ((check is null ? value.Trim() : check(sequence.Children[i], $"{path}.{key}[{i}]", value.Trim())) is { } checkedValue)
                    {
                        result.Add(checkedValue);
                    }
                }
                else
                {
                    Error(sequence.Children[i], $"{path}.{key}[{i}]", SpecErrorCodes.WrongShape, $"expected {expected}.");
                }
            }

            return result;
        }

        /// <summary>
        /// A validation rule is spliced after <c>RuleFor(x =&gt; x.Field).</c>, so it must end in a call.
        /// A rule that takes nothing (<c>NotEmpty</c>) gets its brackets added; any other rule without
        /// them is an error here instead of a generated validator that doesn't build.
        /// </summary>
        public string? Rule(YamlNode node, string path, string rule)
        {
            if (rule.EndsWith(')'))
            {
                return rule;
            }

            var bare = rule.Length > 0 && rule.All(c => char.IsLetterOrDigit(c) || c == '_');
            if (bare && SpecDefinition.RulesWithoutArguments.Contains(rule))
            {
                return rule + "()";
            }

            var example = SpecDefinition.RuleExamples.FirstOrDefault(e => e.StartsWith(rule + "(", StringComparison.Ordinal));
            var message = bare && SpecDefinition.KnownRules.Contains(rule)
                ? $"'{rule}' needs its arguments in brackets, like '{example ?? rule + "(...)"}'."
                : $"'{rule}' isn't a rule call: each rule ends in brackets, like 'NotEmpty()' or 'GreaterThan(0)'.";
            Error(node, path, SpecErrorCodes.InvalidValue, message, example);
            return null;
        }
    }
}
