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

    public List<FeatureModel> Features { get; init; } = new();
}
