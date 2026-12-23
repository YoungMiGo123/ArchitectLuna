using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Core.Packs;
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
        };
        var solutionObject = new ScriptObject();
        foreach (var (key, value) in solution)
        {
            solutionObject[key] = value;
        }

        foreach (var (template, entry) in _added)
        {
            foreach (var (scope, where) in Scopes(model, context, template.Scope))
            {
                var globals = new ScriptObject { ["solution"] = solutionObject, ["layout"] = layout };
                foreach (var (key, value) in scope)
                {
                    globals[key] = value;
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
    private static IEnumerable<(ScriptObject Variables, string Where)> Scopes(ArchitectModel model, GenerationContext context, PackScope scope)
    {
        if (scope == PackScope.Solution)
        {
            yield return (new ScriptObject(), "for the solution");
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

    private static ScriptObject Imported(object value)
    {
        var result = new ScriptObject();
        result.Import(value, renamer: StandardMemberRenamer.Rename);
        return result;
    }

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
        }

        context.PushGlobal(functions);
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
            var rendered = RenderEntry(fill, model, used, where);
            if (rendered.Length == 0)
            {
                continue;
            }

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
                return new TemplateRenderException($"{fill.Message} (a hook in {entry.SourceName})", fill);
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
