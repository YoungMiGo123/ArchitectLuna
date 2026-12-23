using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Core.Packs;

/// <summary>A pack, or every problem found reading it (each naming the file and the field).</summary>
public sealed record PackLoadResult(LoadedPack? Pack, IReadOnlyList<string> Errors)
{
    public bool Success => Pack is not null && Errors.Count == 0;
}

/// <summary>
/// Reads a pack folder (story 14.2): checks <c>pack.yaml</c> key by key, the way the spec loader does,
/// so a typo is an error and never silently ignored; reads every file in the folder as text and hashes
/// it (<see cref="PackHash"/>); refuses anything that would run (<see cref="PackFiles.IsExecutable"/>).
/// </summary>
public static partial class PackLoader
{
    private static readonly string[] RootKeys = { "id", "version", "description", "engine", "extends", "options", "templates", "elements", "packages" };
    private static readonly string[] ExtendsKeys = { "id", "version" };
    private static readonly string[] OptionKeys = { "type", "default", "values", "description" };
    private static readonly string[] TemplateKeys = { "id", "override", "fill", "path", "for", "when", "output", "ownership", "public" };
    private static readonly string[] ElementKeys = { "schema", "keys" };
    private static readonly string[] ElementKeyKeys = { "on", "schema", "description" };
    private static readonly string[] PackageKeys = { "id", "version", "project", "when" };
    private static readonly string[] PackageProjects = { "api", "application", "domain", "infrastructure" };

    /// <summary>Most files and bytes a pack may hold: a pack is templates and settings, not a library.</summary>
    public const int MaxFiles = 2000;

    public const long MaxBytes = 20 * 1024 * 1024;

    public static PackLoadResult LoadFolder(string folder)
    {
        var errors = new List<string>();
        folder = Path.GetFullPath(folder);
        if (!Directory.Exists(folder))
        {
            return new PackLoadResult(null, new[] { $"pack folder '{folder}' was not found." });
        }

        var manifestPath = Path.Combine(folder, PackEngine.ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return new PackLoadResult(null, new[] { $"'{folder}' has no {PackEngine.ManifestFileName}, so it isn't a pack." });
        }

        var files = ReadFiles(folder, errors);
        if (errors.Count > 0)
        {
            return new PackLoadResult(null, errors);
        }

        var manifest = ReadManifest(files[PackEngine.ManifestFileName], errors);
        if (manifest is not null)
        {
            foreach (var (template, index) in manifest.Templates.Select((t, i) => (t, i)))
            {
                if (!files.ContainsKey(template.Path))
                {
                    errors.Add($"{PackEngine.ManifestFileName}: templates[{index}].path: '{template.Path}' is not a file in the pack.");
                }
            }

            if (manifest.ElementsSchema is { } schema && !files.ContainsKey(schema))
            {
                errors.Add($"{PackEngine.ManifestFileName}: elements.schema: '{schema}' is not a file in the pack.");
            }
            else
            {
                errors.AddRange(PackElements.CheckSchema(manifest, files));
            }
        }

        return errors.Count > 0 || manifest is null
            ? new PackLoadResult(null, errors)
            : new PackLoadResult(new LoadedPack(manifest, folder, files, PackHash.Compute(files)), Array.Empty<string>());
    }

    /// <summary>Every file under the folder as LF text, keyed by its path with forward slashes. Hidden files and folders are skipped.</summary>
    private static Dictionary<string, string> ReadFiles(string folder, List<string> errors)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        long total = 0;
        foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(folder, path).Replace('\\', '/');
            if (relative.Split('/').Any(part => part.StartsWith('.')))
            {
                continue;
            }

            var info = new FileInfo(path);
            if (info.LinkTarget is not null)
            {
                errors.Add($"{relative}: links are not allowed in a pack.");
                continue;
            }

            if (PackFiles.IsExecutable(relative))
            {
                errors.Add($"{relative}: a pack holds templates and settings only, and this file could run. Remove it from the pack.");
                continue;
            }

            total += info.Length;
            if (files.Count >= MaxFiles || total > MaxBytes)
            {
                errors.Add($"the pack is too big (at most {MaxFiles} files and {MaxBytes / 1024 / 1024} MB).");
                break;
            }

            files[relative] = PackHash.Normalise(File.ReadAllText(path));
        }

        return files;
    }

    /// <summary>Reads <c>pack.yaml</c> text. Null when it has errors (added to <paramref name="errors"/>).</summary>
    public static PackManifest? ReadManifest(string yaml, List<string> errors)
    {
        const string file = PackEngine.ManifestFileName;
        var start = errors.Count;
        var stream = new YamlStream();
        try
        {
            stream.Load(new StringReader(yaml));
        }
        catch (YamlException ex)
        {
            errors.Add($"{file} (line {ex.Start.Line}): not valid YAML: {ex.InnerException?.Message ?? ex.Message}");
            return null;
        }

        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode root)
        {
            errors.Add($"{file}: must be a YAML mapping with at least 'id' and 'version'.");
            return null;
        }

        void Error(YamlNode node, string field, string message) => errors.Add($"{file} (line {node.Start.Line}): {field}: {message}");

        CheckKeys(root, "pack", RootKeys, Error);
        var id = Scalar(root, "id");
        if (id is null)
        {
            errors.Add($"{file}: id: required, e.g. 'acme/house-rules'.");
        }
        else if (!IdPattern().IsMatch(id.Value))
        {
            Error(id, "id", $"'{id.Value}' should be lower case letters, digits, '-', '.' and '/', such as acme/house-rules.");
        }
        else if (id.Value == PackEngine.BuiltInPackId)
        {
            Error(id, "id", $"'{PackEngine.BuiltInPackId}' is the built-in pack's id; pick your own, such as acme/house-rules.");
        }

        var versionNode = Scalar(root, "version");
        var version = new PackVersion(0, 0, 0);
        if (versionNode is null)
        {
            errors.Add($"{file}: version: required, a version such as 1.0.0.");
        }
        else if (!PackVersion.TryParse(versionNode.Value, out version))
        {
            Error(versionNode, "version", $"'{versionNode.Value}' is not a version such as 1.0.0.");
        }

        var engine = PackVersionRange.Any;
        if (Scalar(root, "engine") is { } engineNode && !PackVersionRange.TryParse(engineNode.Value, out engine))
        {
            Error(engineNode, "engine", $"'{engineNode.Value}' is not a version range such as \">=1.0 <2.0\" or \"^1.0\".");
        }

        var extends = new PackExtends(PackEngine.BuiltInPackId, PackVersionRange.Any);
        if (Child(root, "extends") is { } extendsNode)
        {
            extends = ReadExtends(extendsNode, Error) ?? extends;
        }

        var options = new List<PackOption>();
        if (Child(root, "options") is { } optionsNode)
        {
            if (optionsNode is not YamlMappingNode optionsMap)
            {
                Error(optionsNode, "options", "should be a mapping of option names, e.g. 'auditing: { type: boolean, default: true }'.");
            }
            else
            {
                foreach (var (key, value) in optionsMap.Children)
                {
                    if (ReadOption(((YamlScalarNode)key).Value ?? string.Empty, value, Error) is { } option)
                    {
                        options.Add(option);
                    }
                }
            }
        }

        var templates = new List<PackTemplate>();
        if (Child(root, "templates") is { } templatesNode)
        {
            if (templatesNode is not YamlSequenceNode sequence)
            {
                Error(templatesNode, "templates", "should be a list of templates.");
            }
            else
            {
                for (var i = 0; i < sequence.Children.Count; i++)
                {
                    if (ReadTemplate(sequence.Children[i], $"templates[{i}]", id?.Value ?? string.Empty, Error) is { } template)
                    {
                        templates.Add(template);
                    }
                }
            }
        }

        foreach (var duplicate in templates.Where(t => t.Kind != PackTemplateKind.Fill).GroupBy(t => (t.Kind, t.Target)).Where(g => g.Count() > 1))
        {
            errors.Add($"{file}: templates: '{duplicate.Key.Target}' is listed {duplicate.Count()} times; list each id once.");
        }

        string? elements = null;
        var elementKeys = new List<PackElement>();
        if (Child(root, "elements") is { } elementsNode)
        {
            if (elementsNode is not YamlMappingNode elementsMap)
            {
                Error(elementsNode, "elements", "should be a mapping such as 'schema: schema/elements.schema.json'.");
            }
            else
            {
                CheckKeys(elementsMap, "elements", ElementKeys, Error);
                elements = RelativePath(Scalar(elementsMap, "schema"), "elements.schema", Error);
                if (Child(elementsMap, "keys") is { } keysNode)
                {
                    if (keysNode is not YamlMappingNode keysMap)
                    {
                        Error(keysNode, "elements.keys", "should be a mapping of key names, e.g. 'sagas: { on: feature, schema: \"#/$defs/sagas\" }'.");
                    }
                    else
                    {
                        foreach (var (key, value) in keysMap.Children)
                        {
                            if (ReadElement(((YamlScalarNode)key).Value ?? string.Empty, value, id?.Value ?? string.Empty, elements, Error) is { } element)
                            {
                                elementKeys.Add(element);
                            }
                        }
                    }
                }
            }
        }

        var packages = new List<PackPackage>();
        if (Child(root, "packages") is { } packagesNode)
        {
            if (packagesNode is not YamlSequenceNode packageList)
            {
                Error(packagesNode, "packages", "should be a list such as '- { id: Polly.Core, version: 8.5.2, project: infrastructure }'.");
            }
            else
            {
                for (var i = 0; i < packageList.Children.Count; i++)
                {
                    if (ReadPackage(packageList.Children[i], $"packages[{i}]", Error) is { } package)
                    {
                        packages.Add(package);
                    }
                }
            }
        }

        foreach (var template in templates.Where(t => t.Scope == PackScope.Element && !Spec.SpecExtensions.IsPackKey(t.Element)))
        {
            errors.Add($"{file}: templates: 'for: {template.Element}' should be solution, feature, entity, command, query or a pack key such as {id?.Value}/sagas.");
        }

        if (errors.Count > start)
        {
            return null;
        }

        return new PackManifest(id!.Value!, version, Scalar(root, "description")?.Value, engine, extends, options, templates, elements)
        {
            Elements = elementKeys,
            Packages = packages,
        };
    }

    private static PackElement? ReadElement(string name, YamlNode node, string packId, string? schemaFile, Action<YamlNode, string, string> error)
    {
        var field = $"elements.keys.{name}";
        if (!ElementNamePattern().IsMatch(name))
        {
            error(node, field, "a key name is letters, digits and '-', starting with a lower-case letter, such as sagas.");
            return null;
        }

        if (node is not YamlMappingNode map)
        {
            error(node, field, "should be a mapping such as '{ on: feature, schema: \"#/$defs/sagas\" }'.");
            return null;
        }

        CheckKeys(map, field, ElementKeyKeys, error);
        var onNode = Child(map, "on");
        var onTexts = onNode switch
        {
            YamlScalarNode { Value: { } one } => new List<string> { one },
            YamlSequenceNode many when many.Children.All(c => c is YamlScalarNode) => many.Children.Select(c => ((YamlScalarNode)c).Value ?? string.Empty).ToList(),
            _ => new List<string>(),
        };
        var on = new List<Spec.SpecLevel>();
        foreach (var onText in onTexts)
        {
            if (!Enum.TryParse<Spec.SpecLevel>(onText, ignoreCase: true, out var level) || onText != onText.ToLowerInvariant())
            {
                error(map, $"{field}.on", $"'{onText}' should be solution, feature, entity, command or query: where the key is written in the spec.");
                return null;
            }

            on.Add(level);
        }

        if (on.Count == 0)
        {
            error(map, $"{field}.on", "required: where the key is written in the spec: solution, feature, entity, command or query, or a list of them such as [command, query].");
            return null;
        }

        var schema = Scalar(map, "schema")?.Value;
        if (schema is not null && (!schema.StartsWith("#", StringComparison.Ordinal) || schemaFile is null))
        {
            error(map, $"{field}.schema", schemaFile is null
                ? "needs 'elements.schema': the JSON Schema file this points into."
                : $"'{schema}' should point into elements.schema, such as \"#/$defs/{name}\".");
            return null;
        }

        return new PackElement(name, $"{packId}/{name}", on, schema, Scalar(map, "description")?.Value);
    }

    private static PackPackage? ReadPackage(YamlNode node, string field, Action<YamlNode, string, string> error)
    {
        if (node is not YamlMappingNode map)
        {
            error(node, field, "should be a mapping such as '{ id: Polly.Core, version: 8.5.2, project: infrastructure }'.");
            return null;
        }

        CheckKeys(map, field, PackageKeys, error);
        var id = Scalar(map, "id")?.Value;
        var version = Scalar(map, "version")?.Value;
        var project = Scalar(map, "project")?.Value ?? "application";
        if (id is null || !PackageIdPattern().IsMatch(id))
        {
            error(map, $"{field}.id", $"'{id}' should be a NuGet package id such as Polly.Core.");
            return null;
        }

        if (version is null || !PackVersion.TryParse(version.Split('-')[0], out _))
        {
            error(map, $"{field}.version", $"'{version}' should be an exact version such as 8.5.2: packs pin their packages.");
            return null;
        }

        if (!PackageProjects.Contains(project, StringComparer.Ordinal))
        {
            error(map, $"{field}.project", $"'{project}' should be one of: {string.Join(", ", PackageProjects)} (in a vertical slice they are all the Api project).");
            return null;
        }

        return new PackPackage(id, version, project, Scalar(map, "when")?.Value);
    }

    private static PackExtends? ReadExtends(YamlNode node, Action<YamlNode, string, string> error)
    {
        if (node is YamlScalarNode scalar)
        {
            return new PackExtends(scalar.Value ?? PackEngine.BuiltInPackId, PackVersionRange.Any);
        }

        if (node is not YamlMappingNode map)
        {
            error(node, "extends", "should be a pack id, or 'id' and 'version' (a range such as ^1.0).");
            return null;
        }

        CheckKeys(map, "extends", ExtendsKeys, error);
        var range = PackVersionRange.Any;
        if (Scalar(map, "version") is { } versionNode && !PackVersionRange.TryParse(versionNode.Value, out range))
        {
            error(versionNode, "extends.version", $"'{versionNode.Value}' is not a version range such as ^1.0.");
        }

        return new PackExtends(Scalar(map, "id")?.Value ?? PackEngine.BuiltInPackId, range);
    }

    private static PackOption? ReadOption(string name, YamlNode node, Action<YamlNode, string, string> error)
    {
        var field = $"options.{name}";
        if (!OptionNamePattern().IsMatch(name))
        {
            error(node, field, "an option name is letters, digits and '_', starting with a letter, such as auditing.");
            return null;
        }

        if (node is not YamlMappingNode map)
        {
            error(node, field, "should be a mapping such as '{ type: boolean, default: true }'.");
            return null;
        }

        CheckKeys(map, field, OptionKeys, error);
        var typeText = Scalar(map, "type")?.Value ?? "string";
        PackOptionType? type = typeText switch
        {
            "string" => PackOptionType.String,
            "boolean" => PackOptionType.Boolean,
            "number" => PackOptionType.Number,
            _ => null,
        };
        if (type is null)
        {
            error(map, $"{field}.type", $"'{typeText}' should be string, boolean or number.");
            return null;
        }

        var values = new List<string>();
        if (Child(map, "values") is { } valuesNode)
        {
            if (valuesNode is YamlSequenceNode list && list.Children.All(c => c is YamlScalarNode))
            {
                values.AddRange(list.Children.Select(c => ((YamlScalarNode)c).Value ?? string.Empty));
            }
            else
            {
                error(valuesNode, $"{field}.values", "should be a list of allowed values.");
            }
        }

        var defaultValue = Scalar(map, "default")?.Value;
        if (defaultValue is not null && PackOptions.Check(type.Value, values, defaultValue) is { } problem)
        {
            error(map, $"{field}.default", problem);
        }

        return new PackOption(name, type.Value, defaultValue, values, Scalar(map, "description")?.Value);
    }

    private static PackTemplate? ReadTemplate(YamlNode node, string field, string packId, Action<YamlNode, string, string> error)
    {
        if (node is not YamlMappingNode map)
        {
            error(node, field, "should be a mapping with 'override', 'fill' or 'id', and 'path'.");
            return null;
        }

        CheckKeys(map, field, TemplateKeys, error);
        var targets = new[] { ("override", PackTemplateKind.Override), ("fill", PackTemplateKind.Fill), ("id", PackTemplateKind.Add) }
            .Where(t => Scalar(map, t.Item1) is not null)
            .ToList();
        if (targets.Count != 1)
        {
            error(map, field, "needs exactly one of 'override' (replace a template), 'fill' (fill a hook) or 'id' (a new template).");
            return null;
        }

        var (key, kind) = targets[0];
        var target = Scalar(map, key)!.Value ?? string.Empty;
        var path = RelativePath(Scalar(map, "path"), $"{field}.path", error);
        if (Scalar(map, "path") is null)
        {
            error(map, $"{field}.path", "required: the template file, relative to the pack folder.");
        }

        if (kind == PackTemplateKind.Add && !target.StartsWith(packId + "/", StringComparison.Ordinal))
        {
            error(map, $"{field}.id", $"a new template's id starts with the pack's id, e.g. '{packId}/{(target.Contains('/') ? target[(target.LastIndexOf('/') + 1)..] : target)}'.");
        }

        var scope = PackScope.Solution;
        string? element = null;
        if (Scalar(map, "for") is { } forNode)
        {
            if (Spec.SpecExtensions.IsPackKey(forNode.Value))
            {
                scope = PackScope.Element;
                element = forNode.Value;
            }
            else if (!Enum.TryParse<PackScope>(forNode.Value, ignoreCase: true, out scope) || forNode.Value != forNode.Value?.ToLowerInvariant() || scope == PackScope.Element)
            {
                error(forNode, $"{field}.for", $"'{forNode.Value}' should be solution, feature, entity, command, query or a pack key such as {packId}/sagas.");
            }
        }

        var ownership = PackOwnership.Generated;
        if (Scalar(map, "ownership") is { } ownershipNode)
        {
            ownership = ownershipNode.Value switch
            {
                "generated" => PackOwnership.Generated,
                "once" or "scaffold-once" => PackOwnership.Once,
                _ => Invalid(ownershipNode, $"{field}.ownership", $"'{ownershipNode.Value}' should be generated or once."),
            };
        }

        var isPublic = true;
        if (Scalar(map, "public") is { } publicNode && !bool.TryParse(publicNode.Value, out isPublic))
        {
            error(publicNode, $"{field}.public", "should be true or false.");
        }

        var output = Scalar(map, "output")?.Value;
        if (kind == PackTemplateKind.Add && string.IsNullOrWhiteSpace(output))
        {
            error(map, $"{field}.output", "required for a new template: where its file goes, e.g. \"{{ layout.domain.path }}/Audit/{{ entity.name }}AuditLog.cs\".");
        }

        if (kind != PackTemplateKind.Add)
        {
            foreach (var addOnly in new[] { "for", "when", "output", "ownership", "public" }.Where(k => Child(map, k) is not null))
            {
                error(map, $"{field}.{addOnly}", $"only a new template (with 'id') takes '{addOnly}'; an {key} keeps the output of the template it changes.");
            }
        }

        return path is null ? null : new PackTemplate(kind, target, path, scope, Scalar(map, "when")?.Value, output, ownership, isPublic) { Element = element };

        PackOwnership Invalid(YamlNode at, string name, string message)
        {
            error(at, name, message);
            return PackOwnership.Generated;
        }
    }

    /// <summary>A path inside the pack folder, with forward slashes; null (and an error) when it leaves the folder.</summary>
    private static string? RelativePath(YamlScalarNode? node, string field, Action<YamlNode, string, string> error)
    {
        if (node?.Value is not { Length: > 0 } value)
        {
            return null;
        }

        var normalised = value.Replace('\\', '/');
        if (Path.IsPathRooted(normalised) || normalised.Split('/').Any(part => part is ".." or ""))
        {
            error(node, field, $"'{value}' must be a path inside the pack folder, such as templates/validator.sbn.");
            return null;
        }

        return normalised.StartsWith("./", StringComparison.Ordinal) ? normalised[2..] : normalised;
    }

    private static void CheckKeys(YamlMappingNode map, string at, string[] allowed, Action<YamlNode, string, string> error)
    {
        foreach (var key in map.Children.Keys.OfType<YamlScalarNode>())
        {
            if (!allowed.Contains(key.Value, StringComparer.Ordinal))
            {
                var hint = Spec.SpecSuggestions.Closest(key.Value, allowed) is { } close ? $" Did you mean '{close}'?" : string.Empty;
                error(key, $"{at}.{key.Value}", $"unknown key. Allowed: {string.Join(", ", allowed)}.{hint}");
            }
        }
    }

    private static YamlNode? Child(YamlMappingNode map, string key) =>
        map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

    private static YamlScalarNode? Scalar(YamlMappingNode map, string key) =>
        Child(map, key) as YamlScalarNode is { Value: not null and not "" } scalar ? scalar : null;

    [GeneratedRegex("^[a-z0-9][a-z0-9.-]*(/[a-z0-9][a-z0-9.-]*)*$")]
    private static partial Regex IdPattern();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*$")]
    private static partial Regex OptionNamePattern();

    [GeneratedRegex("^[a-z][a-zA-Z0-9-]*$")]
    private static partial Regex ElementNamePattern();

    [GeneratedRegex("^[A-Za-z0-9_][A-Za-z0-9_.-]*$")]
    private static partial Regex PackageIdPattern();
}

/// <summary>Option values: checked against the pack's declared type and allowed values.</summary>
public static class PackOptions
{
    /// <summary>Why <paramref name="value"/> isn't allowed, or null when it is.</summary>
    public static string? Check(PackOptionType type, IReadOnlyList<string> values, string value)
    {
        if (type == PackOptionType.Boolean && value is not ("true" or "false"))
        {
            return $"'{value}' should be true or false.";
        }

        if (type == PackOptionType.Number && !decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            return $"'{value}' should be a number.";
        }

        if (values.Count > 0 && !values.Contains(value, StringComparer.Ordinal))
        {
            return $"'{value}' should be one of: {string.Join(", ", values)}.";
        }

        return null;
    }
}
