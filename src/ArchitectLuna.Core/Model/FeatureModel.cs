using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

public sealed class FeatureModel
{
    public required string Name { get; init; }

    /// <summary>
    /// The module (bounded context) this feature belongs to, or null for none. A module's code goes
    /// under <c>Features/{Module}/</c> and its routes under <c>/api/{module}/</c>; see
    /// docs/plans/012-modules-split-specs-wolverine-db.md.
    /// </summary>
    public string? Module { get; init; }

    public List<EntityModel> Entities { get; init; } = new();

    public List<CommandModel> Commands { get; init; } = new();

    public List<QueryModel> Queries { get; init; } = new();

    /// <summary>Pack keys written on this element in the spec (<c>luna-saga/sagas</c>), each value as compact JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public Dictionary<string, string>? Extensions { get; set; }
}
