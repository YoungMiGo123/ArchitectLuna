using System.Security.Cryptography;
using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ArchitectLuna.Core.Packs;

// SPIKE (docs/plans/008-template-packs-and-language-neutral-core.md, "Spike"). Proves that a
// template from a local pack folder can replace one built-in template without changing any other
// generated file, that the pack is identified by a content hash so output never changes silently,
// and that a pack overriding a template that does not exist is rejected up front. The real pack
// format (template ids, `for`/`output`/`when`, ownership, engine ranges, git sources, lock file)
// is designed in plan 008 and built in Sprint 3; do not extend this spike in place.

/// <summary>The <c>pack.yaml</c> at the root of a pack folder (spike subset of the plan-008 format).</summary>
public sealed class PackManifest
{
    public string? Id { get; set; }

    public string? Version { get; set; }

    /// <summary>The pack this one builds on, as <c>id</c> or <c>id@range</c>. Spike: only the id is checked.</summary>
    public string? Extends { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// A loaded pack: its manifest, folder, the templates it ships (keyed <c>{Group}/{File}</c>, the same
/// keys the built-in templates use, e.g. <c>Shared/Validator.cs.sbn</c>), and a SHA-256 over its
/// content so a run can say exactly which pack content produced its output.
/// </summary>
public sealed record TemplatePack(
    string Id,
    string Version,
    string? Extends,
    string Directory,
    IReadOnlyDictionary<string, string> Templates,
    string ContentHash)
{
    public const string ManifestFileName = "pack.yaml";
    public const string TemplatesFolder = "templates";

    /// <summary>The only base pack in the spike: today's built-in .NET templates.</summary>
    public const string BuiltInBaseId = "dotnet-api";

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public string ShortHash => ContentHash[..12];

    /// <summary>
    /// Loads and checks a pack folder. <paramref name="knownTemplateKeys"/> is the set of templates
    /// the base offers; a pack shipping any other template is rejected (a typo would otherwise be
    /// ignored and the override would silently never apply).
    /// </summary>
    public static TemplatePack Load(string directory, IReadOnlySet<string> knownTemplateKeys)
    {
        var fullDirectory = Path.GetFullPath(directory);
        var manifestPath = Path.Combine(fullDirectory, ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            throw new TemplatePackException($"Template pack folder '{directory}' has no {ManifestFileName}.");
        }

        var manifest = Deserializer.Deserialize<PackManifest>(File.ReadAllText(manifestPath)) ?? new PackManifest();
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            errors.Add("'id' is required");
        }

        if (string.IsNullOrWhiteSpace(manifest.Version) || !IsSemVer(manifest.Version))
        {
            errors.Add($"'version' must be a semantic version like 1.0.0 (got '{manifest.Version}')");
        }

        var extendsId = manifest.Extends?.Split('@', 2)[0].Trim();
        if (extendsId is not null && extendsId != BuiltInBaseId)
        {
            errors.Add($"'extends' names '{extendsId}', but the only base pack available is '{BuiltInBaseId}'");
        }

        var templates = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var templatesRoot = Path.Combine(fullDirectory, TemplatesFolder);
        if (System.IO.Directory.Exists(templatesRoot))
        {
            foreach (var file in System.IO.Directory.EnumerateFiles(templatesRoot, "*", SearchOption.AllDirectories))
            {
                var key = Path.GetRelativePath(templatesRoot, file).Replace(Path.DirectorySeparatorChar, '/');
                if (!knownTemplateKeys.Contains(key))
                {
                    errors.Add($"templates/{key} does not match a built-in template, so it would never be used. Built-in templates: {string.Join(", ", knownTemplateKeys.Order(StringComparer.Ordinal))}");
                    continue;
                }

                templates[key] = NormalizeLineEndings(File.ReadAllText(file));
            }
        }

        if (errors.Count > 0)
        {
            throw new TemplatePackException($"Template pack '{manifest.Id ?? directory}' ({manifestPath}) is invalid: {string.Join("; ", errors)}.");
        }

        var hash = ComputeContentHash(NormalizeLineEndings(File.ReadAllText(manifestPath)), templates);
        return new TemplatePack(manifest.Id!, manifest.Version!, manifest.Extends, fullDirectory, templates, hash);
    }

    /// <summary>
    /// SHA-256 over the manifest and every template (sorted by key, line endings normalised to LF),
    /// so the same pack content hashes the same on every machine and any edit changes it.
    /// </summary>
    public static string ComputeContentHash(string manifestText, IReadOnlyDictionary<string, string> templates)
    {
        var builder = new StringBuilder();
        builder.Append(ManifestFileName).Append('\n').Append(manifestText).Append('\0');
        foreach (var (key, text) in templates.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            builder.Append(key).Append('\n').Append(text).Append('\0');
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static string NormalizeLineEndings(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    private static bool IsSemVer(string value)
    {
        var core = value.Split('-', '+')[0].Split('.');
        return core.Length == 3 && core.All(part => part.Length > 0 && part.All(char.IsAsciiDigit));
    }
}

public sealed class TemplatePackException(string message) : Exception(message);

/// <summary>
/// SPIKE: <c>.architect/packs.yaml</c> lists local pack folders, relative to the solution root.
/// Later packs win over earlier ones. Plan 008 replaces this with <c>packs:</c> in the spec plus a
/// lock file.
/// </summary>
public static class WorkspacePacks
{
    public const string FileName = "packs.yaml";

    private sealed class PacksFile
    {
        public List<PackReference> Packs { get; set; } = new();
    }

    private sealed class PackReference
    {
        public string? Path { get; set; }
    }

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();

    /// <summary>The packs configured for the solution at <paramref name="root"/>; empty when there is no packs.yaml.</summary>
    public static IReadOnlyList<TemplatePack> Load(string root, IReadOnlySet<string> knownTemplateKeys)
    {
        var path = System.IO.Path.Combine(root, ".architect", FileName);
        if (!File.Exists(path))
        {
            return Array.Empty<TemplatePack>();
        }

        var file = Deserializer.Deserialize<PacksFile>(File.ReadAllText(path)) ?? new PacksFile();
        var packs = new List<TemplatePack>();
        foreach (var reference in file.Packs)
        {
            if (string.IsNullOrWhiteSpace(reference.Path))
            {
                throw new TemplatePackException($".architect/{FileName}: every entry needs a 'path'.");
            }

            packs.Add(TemplatePack.Load(System.IO.Path.Combine(root, reference.Path), knownTemplateKeys));
        }

        var duplicate = packs.GroupBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new TemplatePackException($".architect/{FileName} lists pack '{duplicate.Key}' more than once.");
        }

        return packs;
    }
}
