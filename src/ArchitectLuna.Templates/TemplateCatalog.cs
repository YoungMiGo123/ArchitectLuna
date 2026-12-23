using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;

namespace ArchitectLuna.Templates;

/// <summary>A pack to use, with the option values the spec gives it.</summary>
public sealed record PackLayer(LoadedPack Pack, IReadOnlyDictionary<string, string> Options);

/// <summary>A template failed to render: names the pack, the template file, the line and what went wrong.</summary>
public sealed class TemplateRenderException(string message, Exception? inner = null) : InvalidOperationException(message, inner);

/// <summary>
/// Every template a generation run can use, by id, in layers (story 14.3, plan 020): the built-in
/// <c>dotnet-api</c> pack, then each pack in spec order. The last layer that overrides an id wins;
/// every fill of a hook is inserted, in layer order; <c>include "id"</c> resolves through the same
/// layers. Pack text renders in strict mode (an unknown variable or member is an error naming the
/// pack, file, line and name); built-in text renders exactly as it always has, so a run with no packs
/// produces the same bytes.
/// </summary>
public sealed class TemplateCatalog
{
    private sealed record Entry(string Id, string Text, LoadedPack? Pack, string SourceName);

    private readonly Dictionary<string, Entry> _templates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Entry>> _fills = new(StringComparer.Ordinal);
    private readonly List<(PackTemplate Template, Entry Entry)> _added = new();
    private readonly Dictionary<string, ScriptObject> _options = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Template> _parsed = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<string, string[]> _attribution = new();
    private ScriptObject? _bound;
    private ScriptObject? _current;
    private ScriptObject? _tests;

    private TemplateCatalog(IReadOnlyList<PackLayer> layers)
    {
        Layers = layers;
        foreach (var (id, text) in BuiltInPack.Text)
        {
            var (folder, file) = BuiltInPack.Templates[id];
            _templates[id] = new Entry(id, text, null, $"{folder}/{file}");
        }
    }

    /// <summary>Only the built-in pack: today's output.</summary>
    public static TemplateCatalog BuiltIn { get; } = new(Array.Empty<PackLayer>());

    /// <summary>The packs in this catalog, in layer order (the built-in pack not included).</summary>
    public IReadOnlyList<PackLayer> Layers { get; }

    public bool HasPacks => Layers.Count > 0;

    /// <summary>
    /// Layers the packs over the built-in pack, checking each against the engine, the pack it extends,
    /// the ids it may override or fill and the options it declares. Every problem is returned at once;
    /// the catalog is null when there is any.
    /// </summary>
    public static (TemplateCatalog? Catalog, IReadOnlyList<string> Errors) Compose(IReadOnlyList<PackLayer> layers)
    {
        var errors = new List<string>();
        var catalog = new TemplateCatalog(layers);
        var publicTemplates = new HashSet<string>(BuiltInPack.Templates.Keys, StringComparer.Ordinal);
        var hooks = new HashSet<string>(BuiltInPack.Hooks.Keys, StringComparer.Ordinal);
        var loaded = new Dictionary<string, PackVersion> { [PackEngine.BuiltInPackId] = BuiltInPack.Version };

        foreach (var (pack, values) in layers)
        {
            var manifest = pack.Manifest;
            var name = pack.DisplayName;
            if (loaded.ContainsKey(manifest.Id))
            {
                errors.Add($"{name}: listed twice in packs; list each pack once.");
                continue;
            }

            if (!manifest.Engine.Includes(PackEngine.Version))
            {
                errors.Add($"{name} needs engine {manifest.Engine}; this ArchitectLuna is engine {PackEngine.Version}.");
            }

            if (!loaded.TryGetValue(manifest.Extends.Id, out var baseVersion))
            {
                errors.Add($"{name} extends '{manifest.Extends.Id}', which isn't loaded before it. List '{manifest.Extends.Id}' earlier in packs.");
            }
            else if (!manifest.Extends.Version.Includes(baseVersion))
            {
                errors.Add($"{name} works with {manifest.Extends.Id} {manifest.Extends.Version}, but {manifest.Extends.Id} {baseVersion} is in use.");
            }

            catalog._options[manifest.Id] = OptionsObject(manifest, values, name, errors);

            foreach (var template in manifest.Templates)
            {
                var entry = new Entry(template.Target, pack.TextOf(template), pack, $"{manifest.Id}:{template.Path}");
                switch (template.Kind)
                {
                    case PackTemplateKind.Override when !publicTemplates.Contains(template.Target):
                        errors.Add($"{name}: override '{template.Target}' isn't a public template. Public templates: {string.Join(", ", publicTemplates.Order(StringComparer.Ordinal))}.");
                        break;
                    case PackTemplateKind.Override:
                        catalog._templates[template.Target] = entry;
                        if (catalog._added.FindIndex(a => a.Template.Target == template.Target) is var index and >= 0)
                        {
                            catalog._added[index] = (catalog._added[index].Template, entry);
                        }

                        break;
                    case PackTemplateKind.Fill when !hooks.Contains(template.Target):
                        errors.Add($"{name}: fill '{template.Target}' isn't a public hook. Public hooks: {string.Join(", ", hooks.Order(StringComparer.Ordinal))}.");
                        break;
                    case PackTemplateKind.Fill:
                        if (!catalog._fills.TryGetValue(template.Target, out var fills))
                        {
                            catalog._fills[template.Target] = fills = new List<Entry>();
                        }

                        fills.Add(entry);
                        break;
                    default:
                        if (catalog._templates.ContainsKey(template.Target))
                        {
                            errors.Add($"{name}: a template '{template.Target}' already exists; use 'override' to replace it.");
                            break;
                        }

                        catalog._templates[template.Target] = entry;
                        catalog._added.Add((template, entry));
                        if (template.Public)
                        {
                            publicTemplates.Add(template.Target);
                        }

                        break;
                }
            }

            loaded[manifest.Id] = manifest.Version;
        }

        var declaredKeys = layers.SelectMany(l => l.Pack.Manifest.Elements).Select(e => e.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var (pack, _) in layers)
        {
            foreach (var template in pack.Manifest.Templates.Where(t => t.Scope == PackScope.Element && !declaredKeys.Contains(t.Element!)))
            {
                errors.Add($"{pack.DisplayName}: template '{template.Target}' is for '{template.Element}', which no pack in packs: declares. Declared keys: {(declaredKeys.Count == 0 ? "none" : string.Join(", ", declaredKeys.Order(StringComparer.Ordinal)))}.");
            }
        }

        if (errors.Count > 0)
        {
            return (null, errors);
        }

        // Parse every pack template now, so a syntax error stops the run before anything renders.
        foreach (var entry in catalog._templates.Values.Concat(catalog._fills.Values.SelectMany(f => f)).Where(e => e.Pack is not null))
        {
            try
            {
                catalog.Parse(entry);
            }
            catch (TemplateRenderException ex)
            {
                errors.Add(ex.Message);
            }
        }

        return errors.Count > 0 ? (null, errors) : (catalog, Array.Empty<string>());
    }

    private static ScriptObject OptionsObject(PackManifest manifest, IReadOnlyDictionary<string, string> values, string name, List<string> errors)
    {
        var options = new ScriptObject();
        foreach (var key in values.Keys.Where(k => manifest.Options.All(o => o.Name != k)))
        {
            var known = manifest.Options.Count == 0 ? "It has no options." : $"Its options: {string.Join(", ", manifest.Options.Select(o => o.Name))}.";
            errors.Add($"{name}: option '{key}' isn't one this pack has. {known}");
        }

        foreach (var option in manifest.Options)
        {
            var value = values.TryGetValue(option.Name, out var given) ? given : option.Default;
            if (value is not null && PackOptions.Check(option.Type, option.Values, value) is { } problem)
            {
                errors.Add($"{name}: option '{option.Name}': {problem}");
                continue;
            }

            options[option.Name] = (option.Type, value) switch
            {
                (_, null) => null,
                (PackOptionType.Boolean, _) => value == "true",
                (PackOptionType.Number, _) => decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture),
                _ => value,
            };
        }

        return options;
    }

    /// <summary>Renders the template with the given built-in id (<see cref="BuiltInPack.Templates"/>), or whatever a pack replaced it with.</summary>
    public string Render(string folder, string fileName, object model)
    {
        var entry = _templates[BuiltInPack.IdOf(folder, fileName)];
        var used = new HashSet<string>(StringComparer.Ordinal);
        var text = RenderEntry(entry, model, used);
        if (used.Count > 0)
        {
            _attribution.AddOrUpdate(text, used.Order(StringComparer.Ordinal).ToArray());
        }

        return text;
    }

    /// <summary>
    /// The packs that shaped text this catalog rendered (looked up by the string instance it returned).
    /// Used to say which files a pack changes; empty for built-in output.
    /// </summary>
    public IReadOnlyList<string> PacksOf(string renderedText) =>
        _attribution.TryGetValue(renderedText, out var packs) ? packs : Array.Empty<string>();

    /// <summary>
    /// Gives pack templates the solution they render for (docs/plans/024-pattern-packs.md): every pack
    /// template, override and fill too, then sees <c>solution</c> and <c>layout</c>. Call once per run,
    /// before rendering; does nothing for a catalog without packs.
    /// </summary>
    public void Bind(ArchitectModel model, GenerationContext context, IReadOnlyDictionary<string, object?> solution)
    {
        if (!HasPacks)
        {
            return;
        }

        var solutionObject = new ScriptObject();
        foreach (var (key, value) in solution)
        {
            solutionObject[key] = value;
        }

        solutionObject["extensions"] = ExtensionsOf(model) is { } solutionExtensions ? ToScript(solutionExtensions) : new ScriptObject();
        _tests = new ScriptObject
        {
            ["api"] = $"tests/{model.SolutionName}.Api.Tests",
            ["application"] = model.Layout == SolutionLayout.CleanArchitecture ? $"tests/{model.SolutionName}.Application.Tests" : null,
            ["infrastructure"] = model.Layout == SolutionLayout.CleanArchitecture ? $"tests/{model.SolutionName}.Infrastructure.Tests" : null,
        };

        _bound = new ScriptObject
        {
            ["solution"] = solutionObject,
            ["layout"] = new ScriptObject
            {
                ["api"] = Target(context.Api),
                ["application"] = Target(context.Application),
                ["domain"] = Target(context.Domain),
                ["infrastructure"] = Target(context.Infrastructure),
                ["tests"] = _tests,
            },
            ["features"] = new ScriptArray(model.Features.Select(feature => FeatureObject(feature, context))),
            ["extensions"] = ExtensionsOf(model) is { } extensions ? ToScript(extensions) : new ScriptObject(),
        };
    }

    /// <summary>A feature as pack templates see it, with <c>path</c> and <c>namespace</c> of its Application slice.</summary>
    private static ScriptObject FeatureObject(FeatureModel feature, GenerationContext context)
    {
        var featureObject = Imported(feature);
        var slice = context.Application.ForFeature(feature);
        featureObject["path"] = slice.ProjectRoot;
        featureObject["namespace"] = slice.RootNamespace;
        return featureObject;
    }

    /// <summary>
    /// While the returned scope is open, pack templates (overrides and hook fills) see the element being
    /// generated: <c>feature</c>, and <c>command</c> or <c>query</c> (also as <c>operation</c>) or <c>entity</c>,
    /// each with its pack keys (<c>ext command "luna-chain/chain"</c>). Generation is sequential, so one scope
    /// at a time.
    /// </summary>
    public IDisposable Within(FeatureModel feature, object? element = null)
    {
        if (!HasPacks)
        {
            return NoScope.Instance;
        }

        var scope = new ScriptObject
        {
            ["feature"] = _bound?["features"] is ScriptArray features ? features.OfType<ScriptObject>().FirstOrDefault(f => f["name"] as string == feature.Name && f["module"] as string == feature.Module) ?? Imported(feature) : Imported(feature),
            ["command"] = null,
            ["query"] = null,
            ["operation"] = null,
            ["entity"] = null,
        };
        switch (element)
        {
            case CommandModel command:
                scope["command"] = scope["operation"] = Imported(command);
                break;
            case QueryModel query:
                scope["query"] = scope["operation"] = Imported(query);
                break;
            case EntityModel entity:
                scope["entity"] = Imported(entity);
                break;
        }

        var previous = _current;
        _current = scope;
        return new Scope(() => _current = previous);
    }

    private sealed class Scope(Action close) : IDisposable
    {
        public void Dispose() => close();
    }

    private sealed class NoScope : IDisposable
    {
        public static readonly NoScope Instance = new();

        public void Dispose()
        {
        }
    }

    /// <summary>The NuGet packages the packs need (<c>packages:</c>), by project path, those whose <c>when</c> holds.</summary>
    public IReadOnlyList<(string ProjectRoot, string Id, string Version, string Pack)> Packages(GenerationContext context)
    {
        var result = new List<(string, string, string, string)>();
        foreach (var (pack, _) in Layers)
        {
            foreach (var package in pack.Manifest.Packages)
            {
                var entry = new Entry($"{pack.Id}/packages", string.Empty, pack, $"{pack.Id}:{PackEngine.ManifestFileName}");
                if (package.When is { } when && !IsTrue(Evaluate(entry, $"{{{{ if ({when}) }}}}true{{{{ end }}}}", "when", new ScriptObject(), $"for package {package.Id}")))
                {
                    continue;
                }

                var target = package.Project switch
                {
                    "api" => context.Api,
                    "domain" => context.Domain,
                    "infrastructure" => context.Infrastructure,
                    _ => context.Application,
                };
                result.Add((target.ProjectRoot, package.Id, package.Version, pack.Id));
            }
        }

        return result;
    }

    /// <summary>
    /// <c>PackRegistrations.cs</c> in the Api project when a pack fills a <c>registrations.*</c> hook: the
    /// services and request pipeline steps the packs add, run by ASP.NET Core as the app starts
    /// (docs/plans/024-pattern-packs.md). Null when no pack registers anything.
    /// </summary>
    public GeneratedFile? RenderRegistrations(GenerationContext context)
    {
        if (!HasPacks || !_fills.Keys.Any(k => k.StartsWith("registrations.", StringComparison.Ordinal)))
        {
            return null;
        }

        var model = new ScriptObject
        {
            ["namespace"] = context.Api.RootNamespace,
            ["has_pipeline"] = _fills.ContainsKey("registrations.app"),
        };
        var used = new HashSet<string>(StringComparer.Ordinal);
        var text = RenderEntry(_templates["shared/pack-registrations"], model, used, "for the solution");
        if (used.Count == 0)
        {
            used.UnionWith(_fills.Where(f => f.Key.StartsWith("registrations.", StringComparison.Ordinal)).SelectMany(f => f.Value).Select(e => e.Pack!.Id));
        }

        return new GeneratedFile($"{context.Api.ProjectRoot}/PackRegistrations.cs", text) { Packs = used.Order(StringComparer.Ordinal).ToArray() };
    }

    /// <summary>
    /// The files packs add (templates with an <c>id</c>), once per element of their scope, in layer and
    /// model order. <paramref name="solution"/> holds the solution settings as the spec names them.
    /// </summary>
    public IReadOnlyList<GeneratedFile> RenderAddedFiles(ArchitectModel model, GenerationContext context, IReadOnlyDictionary<string, object?> solution)
    {
        var files = new List<GeneratedFile>();
        if (_added.Count == 0)
        {
            return files;
        }

        var layout = new ScriptObject
        {
            ["api"] = Target(context.Api),
            ["application"] = Target(context.Application),
            ["domain"] = Target(context.Domain),
            ["infrastructure"] = Target(context.Infrastructure),
            ["tests"] = _tests ?? new ScriptObject(),
        };
        var solutionObject = new ScriptObject();
        foreach (var (key, value) in solution)
        {
            solutionObject[key] = value;
        }

        solutionObject["extensions"] = ExtensionsOf(model) is { } solutionExtensions ? ToScript(solutionExtensions) : new ScriptObject();

        foreach (var (template, entry) in _added)
        {
            foreach (var (scope, where) in Scopes(model, context, template.Scope, template.Element))
            {
                var globals = new ScriptObject { ["solution"] = solutionObject, ["layout"] = layout };
                foreach (var (key, value) in scope)
                {
                    globals[key] = value;
                }

                foreach (var name in new[] { "feature", "entity", "command", "query", "operation" }.Where(n => !globals.ContainsKey(n)))
                {
                    globals[name] = name == "operation" ? globals["command"] ?? globals["query"] : null; // defined, so a template can test it in strict mode
                }

                var owner = template.Target;
                if (template.When is { } when && !IsTrue(Evaluate(entry, $"{{{{ if ({when}) }}}}true{{{{ end }}}}", "when", globals, where)))
                {
                    continue;
                }

                var path = Evaluate(entry, template.Output!, "output", globals, where).Trim().Replace('\\', '/');
                if (path.Length == 0 || Path.IsPathRooted(path) || path.Split('/').Any(part => part is ".." or "") || path.StartsWith(".architect/", StringComparison.Ordinal))
                {
                    throw new TemplateRenderException($"{entry.Pack!.DisplayName}: template '{owner}' {where} puts its file at '{path}', which isn't a path inside the solution.");
                }

                var used = new HashSet<string>(StringComparer.Ordinal) { entry.Pack!.Id };
                var content = RenderEntry(entry, globals, used, where);
                files.Add(new GeneratedFile(path, content)
                {
                    Packs = used.Order(StringComparer.Ordinal).ToArray(),
                    WriteOnce = template.Ownership == PackOwnership.Once,
                });
            }
        }

        return files;
    }

    private static ScriptObject Target(ProjectTarget target) => new() { ["path"] = target.ProjectRoot, ["namespace"] = target.RootNamespace };

    /// <summary>The elements a template runs for, each as the variables it sees and a description for messages.</summary>
    private static IEnumerable<(ScriptObject Variables, string Where)> Scopes(ArchitectModel model, GenerationContext context, PackScope scope, string? element = null)
    {
        if (scope == PackScope.Solution)
        {
            yield return (new ScriptObject(), "for the solution");
            yield break;
        }

        if (scope == PackScope.Element)
        {
            foreach (var use in ElementUses(model, context, element!))
            {
                yield return use;
            }

            yield break;
        }

        foreach (var feature in model.Features)
        {
            var featureObject = Imported(feature);
            var slice = context.Application.ForFeature(feature);
            featureObject["path"] = slice.ProjectRoot;
            featureObject["namespace"] = slice.RootNamespace;
            var featureName = feature.Module is null ? feature.Name : $"{feature.Module}/{feature.Name}";
            switch (scope)
            {
                case PackScope.Feature:
                    yield return (new ScriptObject { ["feature"] = featureObject }, $"for feature {featureName}");
                    break;
                case PackScope.Entity:
                    foreach (var entity in feature.Entities)
                    {
                        yield return (new ScriptObject { ["feature"] = featureObject, ["entity"] = Imported(entity) }, $"for entity {entity.Name} in feature {featureName}");
                    }

                    break;
                case PackScope.Command:
                    foreach (var command in feature.Commands)
                    {
                        yield return (new ScriptObject { ["feature"] = featureObject, ["command"] = Imported(command) }, $"for command {command.Name} in feature {featureName}");
                    }

                    break;
                case PackScope.Query:
                    foreach (var query in feature.Queries)
                    {
                        yield return (new ScriptObject { ["feature"] = featureObject, ["query"] = Imported(query) }, $"for query {query.Name} in feature {featureName}");
                    }

                    break;
            }
        }
    }

    /// <summary>Each use of a pack key: once per list item, or once for any other value, with the element it is on.</summary>
    private static IEnumerable<(ScriptObject Variables, string Where)> ElementUses(ArchitectModel model, GenerationContext context, string key)
    {
        IEnumerable<(ScriptObject, string)> Uses(Dictionary<string, string>? extensions, ScriptObject owner, string where)
        {
            if (extensions is null || !extensions.TryGetValue(key, out var text))
            {
                yield break;
            }

            foreach (var name in new[] { "feature", "entity", "command", "query", "operation" }.Where(n => !owner.ContainsKey(n)))
            {
                owner[name] = null; // defined, so a template can test it in strict mode
            }

            var value = SpecExtensions.Parse(text);
            if (value is System.Text.Json.Nodes.JsonArray items)
            {
                for (var i = 0; i < items.Count; i++)
                {
                    var scope = Copy(owner);
                    scope["element"] = ToScript(items[i]);
                    scope["element_index"] = i;
                    scope["element_key"] = key;
                    yield return (scope, $"for {key}[{i}] on {where}");
                }

                yield break;
            }

            var single = Copy(owner);
            single["element"] = ToScript(value);
            single["element_index"] = 0;
            single["element_key"] = key;
            yield return (single, $"for {key} on {where}");
        }

        foreach (var use in Uses(model.Extensions, new ScriptObject(), "the solution"))
        {
            yield return use;
        }

        foreach (var feature in model.Features)
        {
            var featureObject = Imported(feature);
            var slice = context.Application.ForFeature(feature);
            featureObject["path"] = slice.ProjectRoot;
            featureObject["namespace"] = slice.RootNamespace;
            var featureName = feature.Module is null ? feature.Name : $"{feature.Module}/{feature.Name}";
            var owner = new ScriptObject { ["feature"] = featureObject };
            foreach (var use in Uses(feature.Extensions, owner, $"feature {featureName}"))
            {
                yield return use;
            }

            foreach (var entity in feature.Entities)
            {
                foreach (var use in Uses(entity.Extensions, new ScriptObject { ["feature"] = featureObject, ["entity"] = Imported(entity) }, $"entity {entity.Name} in feature {featureName}"))
                {
                    yield return use;
                }
            }

            foreach (var command in feature.Commands)
            {
                foreach (var use in Uses(command.Extensions, new ScriptObject { ["feature"] = featureObject, ["command"] = Imported(command), ["operation"] = Imported(command) }, $"command {command.Name} in feature {featureName}"))
                {
                    yield return use;
                }
            }

            foreach (var query in feature.Queries)
            {
                foreach (var use in Uses(query.Extensions, new ScriptObject { ["feature"] = featureObject, ["query"] = Imported(query), ["operation"] = Imported(query) }, $"query {query.Name} in feature {featureName}"))
                {
                    yield return use;
                }
            }
        }
    }

    private static ScriptObject Copy(ScriptObject source)
    {
        var copy = new ScriptObject();
        foreach (var (key, value) in source)
        {
            copy[key] = value;
        }

        return copy;
    }

    private static ScriptObject Imported(object value)
    {
        var result = new ScriptObject();
        result.Import(value, renamer: StandardMemberRenamer.Rename);
        if (ExtensionsOf(value) is { } extensions)
        {
            result["extensions"] = ToScript(extensions);
        }

        return result;
    }

    /// <summary>The pack keys of a model element, as parsed JSON; null when it has none (or isn't an element).</summary>
    private static System.Text.Json.Nodes.JsonObject? ExtensionsOf(object? value)
    {
        var extensions = value switch
        {
            ArchitectModel m => m.Extensions,
            FeatureModel f => f.Extensions,
            EntityModel e => e.Extensions,
            CommandModel c => c.Extensions,
            QueryModel q => q.Extensions,
            IDictionary<string, string> d => new Dictionary<string, string>(d),
            _ => null,
        };
        if (extensions is null)
        {
            return null;
        }

        var result = new System.Text.Json.Nodes.JsonObject();
        foreach (var (key, text) in extensions)
        {
            result[key] = SpecExtensions.Parse(text);
        }

        return result;
    }

    /// <summary><c>ext owner "pack/key"</c>: the value of a pack key on a feature, entity, command, query or the solution (null when it isn't there).</summary>
    private static object? Extension(object? owner, string key)
    {
        var extensions = owner switch
        {
            ScriptObject script when script.TryGetValue("extensions", out var inner) => inner,
            ScriptObject => null,
            _ => ExtensionsOf(owner) is { } parsed ? ToScript(parsed) : null,
        };
        return extensions switch
        {
            ScriptObject found => found.TryGetValue(key, out var value) ? value : null,
            IDictionary<string, string> raw => raw.TryGetValue(key, out var text) ? ToScript(SpecExtensions.Parse(text)) : null,
            _ => null,
        };
    }

    /// <summary>A JSON value as Scriban sees it: objects as <see cref="ScriptObject"/> (keys as written), lists as <see cref="ScriptArray"/>.</summary>
    private static object? ToScript(System.Text.Json.Nodes.JsonNode? node) => node switch
    {
        null => null,
        System.Text.Json.Nodes.JsonObject obj => obj.Aggregate(new ScriptObject(), (result, kv) =>
        {
            result[kv.Key] = ToScript(kv.Value);
            return result;
        }),
        System.Text.Json.Nodes.JsonArray array => new ScriptArray(array.Select(ToScript)),
        System.Text.Json.Nodes.JsonValue value => value.GetValueKind() switch
        {
            System.Text.Json.JsonValueKind.True => true,
            System.Text.Json.JsonValueKind.False => false,
            System.Text.Json.JsonValueKind.Number when ElementSchema.AsDecimal(value) is var n && n % 1 == 0 && n is >= int.MinValue and <= int.MaxValue => (int)n,
            System.Text.Json.JsonValueKind.Number => ElementSchema.AsDecimal(value),
            _ => value.GetValue<string>(),
        },
        _ => null,
    };

    private static bool IsTrue(string text) => text.Trim() == "true";

    private string Evaluate(Entry entry, string text, string field, ScriptObject globals, string where)
    {
        var name = $"{entry.SourceName} ({field})";
        var template = Template.Parse(text, name);
        if (template.HasErrors)
        {
            throw new TemplateRenderException($"{entry.Pack!.DisplayName}: '{field}' of template '{entry.Id}' isn't valid: {string.Join("; ", template.Messages)}");
        }

        var context = NewContext(entry, globals, new HashSet<string>(StringComparer.Ordinal));
        try
        {
            return template.Render(context);
        }
        catch (Exception ex) when (ex is Scriban.Syntax.ScriptRuntimeException or InvalidOperationException and not TemplateRenderException)
        {
            throw Failure(entry, ex, where);
        }
    }

    private Template Parse(Entry entry) => _parsed.GetOrAdd(entry.SourceName, _ =>
    {
        var template = Template.Parse(entry.Text, entry.SourceName);
        if (template.HasErrors)
        {
            var who = entry.Pack is null ? "built-in template" : entry.Pack.DisplayName + ":";
            throw new TemplateRenderException($"{who} {entry.SourceName} doesn't parse: {string.Join("; ", template.Messages)}");
        }

        return template;
    });

    private string RenderEntry(Entry entry, object model, HashSet<string> used, string? where = null)
    {
        if (entry.Pack is not null)
        {
            used.Add(entry.Pack.Id);
        }

        var template = Parse(entry);
        var globals = model as ScriptObject ?? Imported(model);
        var context = NewContext(entry, globals, used, model, where);
        try
        {
            return template.Render(context);
        }
        catch (Exception ex) when (ex is Scriban.Syntax.ScriptRuntimeException or InvalidOperationException and not TemplateRenderException)
        {
            throw Failure(entry, ex, where);
        }
    }

    private TemplateContext NewContext(Entry entry, ScriptObject variables, HashSet<string> used, object? model = null, string? where = null)
    {
        var strict = entry.Pack is not null;
        var context = new TemplateContext
        {
            MemberRenamer = StandardMemberRenamer.Rename,
            LoopLimit = 100_000,
            StrictVariables = strict,
            EnableRelaxedMemberAccess = !strict,
            TemplateLoader = new LayeredLoader(this),
        };

        var functions = new ScriptObject();
        functions.Import("hook", new Func<string, string>(hook => RenderHook(hook, model ?? variables, used, where)));
        functions.Import("pascal", new Func<string, string>(NamingConventions.ToPascalCase));
        functions.Import("camel", new Func<string, string>(NamingConventions.ToCamelCase));
        functions.Import("kebab", new Func<string, string>(NamingConventions.ToKebabCase));
        functions.Import("snake", new Func<string, string>(NamingConventions.ToSnakeCase));
        functions.Import("plural", new Func<string, string>(NamingConventions.Pluralize));
        if (entry.Pack is not null)
        {
            functions["options"] = _options.TryGetValue(entry.Pack.Id, out var options) ? options : new ScriptObject();
            functions.Import("ext", new Func<object?, string, object?>(Extension));
            functions.Import("error", new Func<string, string>(message => throw new TemplateRenderException($"{entry.Pack.DisplayName}: {entry.SourceName}{(where is null ? string.Empty : " " + where)}: {message}")));
            var adapter = (_bound?["solution"] as ScriptObject)?["adapter"] as string;
            functions.Import("handler_service", new Func<string, string>(name => adapter == "wolverine" ? name : "_" + name));
        }

        context.PushGlobal(functions);
        if (entry.Pack is not null && _bound is not null)
        {
            context.PushGlobal(_bound);
            if (_current is not null)
            {
                context.PushGlobal(_current);
            }
        }

        context.PushGlobal(variables);
        return context;
    }

    /// <summary>Every fill of a hook, in layer order, as whole lines (each ends with a newline). Empty when nothing fills it.</summary>
    private string RenderHook(string hook, object model, HashSet<string> used, string? where)
    {
        if (!_fills.TryGetValue(hook, out var fills))
        {
            return string.Empty;
        }

        var text = new System.Text.StringBuilder();
        foreach (var fill in fills)
        {
            var shapedBy = new HashSet<string>(StringComparer.Ordinal);
            var rendered = RenderEntry(fill, model, shapedBy, where);
            if (rendered.Length == 0)
            {
                continue; // a fill that adds nothing here doesn't shape this file
            }

            used.UnionWith(shapedBy);

            text.Append(rendered);
            if (!rendered.EndsWith('\n'))
            {
                text.Append('\n');
            }
        }

        return text.ToString();
    }

    private static TemplateRenderException Failure(Entry entry, Exception ex, string? where)
    {
        // A hook's fill failed inside this template: its own message already names its pack, file and line.
        for (var inner = ex.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner is TemplateRenderException fill)
            {
                return new TemplateRenderException(fill.Message.Contains(entry.SourceName, StringComparison.Ordinal) ? fill.Message : $"{fill.Message} (inside {entry.SourceName})", fill);
            }
        }

        var who = entry.Pack is null ? $"built-in template {entry.SourceName}" : $"{entry.Pack.DisplayName}: {entry.SourceName}";
        var detail = ex is Scriban.Syntax.ScriptRuntimeException runtime
            ? $"{(runtime.Span.FileName is { Length: > 0 } file && file != entry.SourceName ? $"in {file} (included), " : string.Empty)}line {runtime.Span.Start.Line + 1}, column {runtime.Span.Start.Column + 1}: {runtime.OriginalMessage}"
            : ex.Message;
        return new TemplateRenderException($"{who}{(where is null ? string.Empty : " " + where)}: {detail}", ex);
    }

    /// <summary><c>include "id"</c> through the same layers as everything else.</summary>
    private sealed class LayeredLoader(TemplateCatalog catalog) : ITemplateLoader
    {
        public string GetPath(TemplateContext context, SourceSpan callerSpan, string templateName) => templateName;

        public string Load(TemplateContext context, SourceSpan callerSpan, string templatePath) =>
            catalog._templates.TryGetValue(templatePath, out var entry)
                ? entry.Text
                : throw new TemplateRenderException($"include \"{templatePath}\" isn't a template id. Ids: {string.Join(", ", catalog._templates.Keys.Order(StringComparer.Ordinal))}.");

        public ValueTask<string> LoadAsync(TemplateContext context, SourceSpan callerSpan, string templatePath) =>
            new(Load(context, callerSpan, templatePath));
    }
}
