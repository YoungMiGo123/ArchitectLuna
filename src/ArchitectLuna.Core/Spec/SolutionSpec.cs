namespace ArchitectLuna.Core.Spec;

/// <summary>
/// The human-facing description of a whole solution, loaded from a spec file by
/// <see cref="SpecLoader"/> (see docs/plans/007-spec-file-apply.md for the file format). Unlike
/// <c>model.yaml</c> it lists only what a person decides: scaffold options, features, entities and
/// their fields, and bespoke commands/queries. CRUD operations are synthesized from entities when
/// <see cref="SpecModelBuilder"/> turns the spec into the Intent Model.
/// </summary>
/// <remarks>
/// Option values are kept as the kebab-case strings the CLI uses (<c>mediator</c>,
/// <c>efcore-postgres</c>, <c>clean-architecture</c>, ...) so Core never has to know the names of
/// concrete adapters or providers; the CLI validates those against its registries through
/// <see cref="SpecVocabulary"/>.
/// </remarks>
public sealed record SolutionSpec(
    string Solution,
    string Adapter,
    string Persistence,
    string Architecture,
    string ApiStyle,
    string Framework,
    string SolutionFormat,
    string DatabaseApplyMode,
    IReadOnlyList<FeatureSpec> Features)
{
    public const int DefaultApiVersion = 1;

    /// <summary>
    /// The version in every route; 0 for <c>none</c>. Null when the spec doesn't say: a new solution
    /// then gets <see cref="DefaultApiVersion"/> and an existing one keeps what it has.
    /// </summary>
    public int? ApiVersion { get; init; }

    /// <summary>Packs that change what is generated (docs/plans/020-packs-foundation.md), in layer order. Empty for none.</summary>
    public IReadOnlyList<PackSpec> Packs { get; init; } = Array.Empty<PackSpec>();

    /// <summary>Pack keys written on this element (<c>luna-saga/sagas:</c>), as JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions { get; init; }

    /// <summary>Every pack key in the spec, with where it was written, for the check against the packs' schemas.</summary>
    public IReadOnlyList<SpecExtensionUse> ExtensionUses { get; init; } = Array.Empty<SpecExtensionUse>();
}

/// <summary>
/// One <c>packs:</c> entry: where the pack comes from (a folder relative to the spec or absolute, or an
/// address whose scheme picks the store: <c>https://</c>, <c>git+https://</c>, <c>nuget:</c>, <c>s3://</c>,
/// <c>azblob://</c>; docs/plans/023-pack-sources.md), the SHA-256 a downloaded file must have, and values
/// for the pack's options. <see cref="Ref"/> (git), <see cref="Version"/> and <see cref="Feed"/> (NuGet)
/// and <see cref="Path"/> (a folder inside what is fetched) are read by the sources that take them.
/// </summary>
public sealed record PackSpec(string Source, string? Sha256 = null, IReadOnlyDictionary<string, string>? Options = null)
{
    public string? Ref { get; init; }

    public string? Version { get; init; }

    public string? Feed { get; init; }

    public string? Path { get; init; }
}

/// <summary>A feature; <see cref="Module"/> is its bounded context, or null for none.</summary>
public sealed record FeatureSpec(
    string Name,
    IReadOnlyList<EntitySpec> Entities,
    IReadOnlyList<CommandSpec> Commands,
    IReadOnlyList<QuerySpec> Queries,
    string? Module = null)
{
    /// <summary>Pack keys written on this element (<c>luna-saga/sagas:</c>), as JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions { get; init; }
}

/// <summary>
/// An entity; null <see cref="Behaviours"/> means the defaults (<see cref="Model.EntityBehaviours"/>).
/// <see cref="RenamedFrom"/> is its previous name, to rename it and keep its table.
/// </summary>
public sealed record EntitySpec(string Name, IReadOnlyList<FieldSpec> Fields, IReadOnlyList<string>? Behaviours = null, string? RenamedFrom = null, NoOverlapSpec? NoOverlap = null)
{
    /// <summary>Pack keys written on this element (<c>luna-saga/sagas:</c>), as JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions { get; init; }
}

/// <summary>An entity's <c>noOverlap</c>: the fields a period runs from and to, what groups rows, and whether the end is taken.</summary>
public sealed record NoOverlapSpec(string From, string To, string? Per = null, bool EndTaken = false);

/// <summary>
/// A field with optional FluentValidation rule expressions (same format as <c>--rule</c>).
/// <see cref="Values"/> are the names a field of type <c>enum</c> can have;
/// <see cref="Default"/> is used when a request leaves the field out.
/// <see cref="ReadOnly"/>, <see cref="References"/> and <see cref="Unique"/> are for entity fields only.
/// </summary>
public sealed record FieldSpec(string Name, string Type, IReadOnlyList<string> Rules, bool ReadOnly = false, string? References = null, bool Unique = false, IReadOnlyList<string>? Values = null, string? Default = null, string? RenamedFrom = null, bool Index = false);

/// <summary>A bespoke command; <see cref="Kind"/> is <c>create</c>, <c>update</c>, <c>delete</c> or <c>action</c>.
/// Its result is an entity (<see cref="Returns"/>), its own fields (<see cref="ResultFields"/>) or, with neither, its Id.</summary>
public sealed record CommandSpec(
    string Name,
    string Kind,
    IReadOnlyList<FieldSpec> Fields,
    string? Route,
    string? Returns = null,
    IReadOnlyList<ParamSpec>? ResultFields = null,
    bool Collection = false)
{
    /// <summary>Pack keys written on this element (<c>luna-saga/sagas:</c>), as JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions { get; init; }
}

/// <summary>
/// A bespoke query. Its result is an entity (<see cref="Returns"/>), its own fields
/// (<see cref="ResultFields"/>) or, with neither, its parameters.
/// </summary>
public sealed record QuerySpec(
    string Name,
    IReadOnlyList<ParamSpec> Params,
    string? Route,
    string? Returns = null,
    IReadOnlyList<ParamSpec>? ResultFields = null,
    bool Collection = false,
    bool Paged = false)
{
    /// <summary>Pack keys written on this element (<c>luna-saga/sagas:</c>), as JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    public IReadOnlyDictionary<string, System.Text.Json.Nodes.JsonNode?>? Extensions { get; init; }
}

/// <summary>A query parameter, or a field an operation returns (which has no <see cref="Rules"/>).</summary>
public sealed record ParamSpec(string Name, string Type, IReadOnlyList<string>? Rules = null);
