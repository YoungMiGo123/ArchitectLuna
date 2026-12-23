using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

/// <summary>
/// Root of the Intent Model persisted at .architect/model.yaml.
/// </summary>
public sealed class ArchitectModel
{
    public int SchemaVersion { get; init; } = 1;

    public required string SolutionName { get; init; }

    public required string Namespace { get; init; }

    /// <summary>
    /// The backend adapter that owns code generation for this model: "mediator" or "wolverine".
    /// </summary>
    public required string Adapter { get; init; }

    /// <summary>
    /// Persistence backend for generated CRUD handlers. Defaults to None, which preserves the
    /// original placeholder-body behavior.
    /// </summary>
    public PersistenceProvider Persistence { get; init; } = PersistenceProvider.None;

    /// <summary>
    /// How generated HTTP endpoints are hosted: Minimal API (default) or Controllers. Both
    /// produce the identical HTTP surface — see <see cref="Model.ApiStyle"/>.
    /// </summary>
    public ApiStyle ApiStyle { get; init; } = ApiStyle.MinimalApi;

    /// <summary>
    /// Output shape: VerticalSlice or CleanArchitecture. No default — a model.yaml missing this
    /// key fails validation instead of silently resolving to VerticalSlice.
    /// </summary>
    public SolutionLayout? Layout { get; init; }

    /// <summary>
    /// Controls when EF Core migrations / Marten schema changes get applied. Defaults to
    /// <see cref="DatabaseApplyMode.Manual"/> so a fresh model never applies changes a developer
    /// didn't ask for.
    /// </summary>
    public DatabaseSettings Database { get; init; } = new();

    /// <summary>
    /// The version in every route: 1 gives <c>/api/v1/...</c>. 0 means none, which is what a
    /// model.yaml from before this setting gets, so its routes don't move.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public int ApiVersion { get; init; }

    /// <summary>
    /// Packs that change what is generated, in layer order (docs/plans/020-packs-foundation.md). A
    /// folder source is relative to the solution root. Null (left out of model.yaml) for none.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public List<PackReference>? Packs { get; set; }

    public List<FeatureModel> Features { get; init; } = new();

    /// <summary>Pack keys written on this element in the spec (<c>luna-saga/sagas</c>), each value as compact JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public Dictionary<string, string>? Extensions { get; set; }
}

/// <summary>A pack the solution uses: where it comes from, the SHA-256 a downloaded file must have, and option values.</summary>
public sealed class PackReference
{
    public string Source { get; set; } = string.Empty;

    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Sha256 { get; set; }

    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public Dictionary<string, string>? Options { get; set; }

    /// <summary>Git: the tag, branch or commit (docs/plans/023-pack-sources.md).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Ref { get; set; }

    /// <summary>NuGet: the package version or range.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Version { get; set; }

    /// <summary>NuGet: the feed (an address, a nuget.config source name, or a folder relative to the solution root).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Feed { get; set; }

    /// <summary>The pack's folder inside what is fetched (a repository, an archive, a package).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public string? Path { get; set; }
}
