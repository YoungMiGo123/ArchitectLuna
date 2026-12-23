using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

/// <summary>
/// The source of truth for a feature's domain data. Everything else — commands, queries,
/// handlers, validators, endpoints — is generated outward from an entity via
/// <see cref="CrudSynthesizer"/>, not authored independently of it.
/// </summary>
public sealed class EntityModel
{
    public required string Name { get; init; }

    public List<FieldModel> Fields { get; init; } = new();

    /// <summary>Names from <see cref="EntityBehaviours"/>; null means <see cref="EntityBehaviours.Default"/>.</summary>
    public List<string>? Behaviours { get; init; }

    /// <summary>
    /// The name this entity had before, so a rename keeps its table and rows (the migration renames the
    /// table) instead of dropping one entity and adding another (docs/plans/017, gap 13).
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public string? RenamedFrom { get; init; }

    /// <summary>Periods of this entity that may not overlap; null for none.</summary>
    [YamlDotNet.Serialization.YamlMember(DefaultValuesHandling = YamlDotNet.Serialization.DefaultValuesHandling.OmitNull)]
    public NoOverlapModel? NoOverlap { get; init; }

    /// <summary>Pack keys written on this element in the spec (<c>luna-saga/sagas</c>), each value as compact JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public Dictionary<string, string>? Extensions { get; set; }
}
