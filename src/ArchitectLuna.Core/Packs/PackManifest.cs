namespace ArchitectLuna.Core.Packs;

/// <summary>
/// What a pack's <c>pack.yaml</c> says (docs/plans/020-packs-foundation.md, decision 1): its id and
/// version, the engine and base pack it works with, the options a spec can set, and its templates.
/// A pack holds templates and settings only; nothing in it ever runs.
/// </summary>
public sealed record PackManifest(
    string Id,
    PackVersion Version,
    string? Description,
    PackVersionRange Engine,
    PackExtends Extends,
    IReadOnlyList<PackOption> Options,
    IReadOnlyList<PackTemplate> Templates,
    string? ElementsSchema = null)
{
    /// <summary>The spec keys this pack adds (<c>elements.keys</c>), each checked against <see cref="ElementsSchema"/> (story 14.10).</summary>
    public IReadOnlyList<PackElement> Elements { get; init; } = Array.Empty<PackElement>();

    /// <summary>NuGet packages the pack's code needs, added to the generated projects (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyList<PackPackage> Packages { get; init; } = Array.Empty<PackPackage>();
}

/// <summary>
/// A spec key a pack adds: written in the spec as <see cref="Key"/> (<c>pack-id/name</c>) on
/// any of <see cref="On"/>, its value checked against <see cref="Schema"/> (a JSON pointer into the pack's
/// elements schema, such as <c>#/$defs/saga</c>; null takes any value).
/// </summary>
public sealed record PackElement(string Name, string Key, IReadOnlyList<Spec.SpecLevel> On, string? Schema, string? Description);

/// <summary>A NuGet package a pack's code needs, in one of the generated projects; <see cref="When"/> is a condition over the solution and options.</summary>
public sealed record PackPackage(string Id, string Version, string Project, string? When = null);

/// <summary>The pack this one builds on, and the versions of it this one works with.</summary>
public sealed record PackExtends(string Id, PackVersionRange Version);

/// <summary>A setting the spec can give the pack (<c>packs: [{ source, options: { name: value } }]</c>).</summary>
public sealed record PackOption(string Name, PackOptionType Type, string? Default, IReadOnlyList<string> Values, string? Description);

public enum PackOptionType
{
    String,
    Boolean,
    Number,
}

/// <summary>How a template takes part: replaces a template by id, fills a hook, or adds new files.</summary>
public enum PackTemplateKind
{
    Override,
    Fill,
    Add,
}

/// <summary>What happens to a file a pack adds on later runs.</summary>
public enum PackOwnership
{
    /// <summary>Rewritten every run (protected regions kept), and removed through the removal guard when no longer planned.</summary>
    Generated,

    /// <summary>Written when it doesn't exist yet, then left to the team.</summary>
    Once,
}

/// <summary>Which elements a template that adds files runs for: once per solution, or once per feature, entity, command or query.</summary>
public enum PackScope
{
    Solution,
    Feature,
    Entity,
    Command,
    Query,

    /// <summary>Once per use of a pack key (<see cref="PackTemplate.Element"/>): per item when its value is a list.</summary>
    Element,
}

/// <summary>
/// One <c>templates:</c> entry. <see cref="Target"/> is the template id overridden, the hook filled, or
/// the new template's own id. <see cref="Path"/> is the template file, relative to the pack folder.
/// </summary>
public sealed record PackTemplate(
    PackTemplateKind Kind,
    string Target,
    string Path,
    PackScope Scope = PackScope.Solution,
    string? When = null,
    string? Output = null,
    PackOwnership Ownership = PackOwnership.Generated,
    bool Public = true)
{
    /// <summary>For <see cref="PackScope.Element"/>: the pack key it runs for (<c>luna-saga/sagas</c>).</summary>
    public string? Element { get; init; }
}

/// <summary>A pack read from disk: its manifest, its files' text and the hash of all of it.</summary>
public sealed record LoadedPack(PackManifest Manifest, string Folder, IReadOnlyDictionary<string, string> Files, string ContentHash)
{
    public string Id => Manifest.Id;

    public string TextOf(PackTemplate template) => Files[template.Path];

    /// <summary>The name used in messages: <c>acme/house-rules 1.0.0</c>.</summary>
    public string DisplayName => $"{Manifest.Id} {Manifest.Version}";
}

/// <summary>The engine side of packs: the version packs check with <c>engine:</c>, and the built-in pack's id.</summary>
public static class PackEngine
{
    public static readonly PackVersion Version = new(1, 0, 0);

    public const string BuiltInPackId = "dotnet-api";

    public const string ManifestFileName = "pack.yaml";

    public const string LockFileName = "packs.lock";
}
