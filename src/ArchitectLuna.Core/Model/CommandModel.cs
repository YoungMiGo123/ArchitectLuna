using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

public sealed class CommandModel
{
    public required string Name { get; init; }

    public CommandKind Kind { get; init; } = CommandKind.Create;

    public List<FieldModel> Fields { get; init; } = new();

    /// <summary>What a bespoke command returns. Empty means the default: just the <c>Id</c>.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public List<ParamModel> ResultFields { get; init; } = new();

    /// <summary>
    /// The entity a bespoke command returns (<c>returns: Invoice</c>); <see cref="ResultFields"/> then
    /// holds its fields, as for <see cref="QueryModel.Returns"/>.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public string? Returns { get; init; }

    /// <summary>True when the command returns a list of its result.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool IsCollection { get; init; }

    /// <summary>
    /// Explicit route override. Null means the adapter infers a default route from
    /// <see cref="Kind"/> (POST /api/{feature} for Create, PUT/DELETE /api/{feature}/{id} for
    /// Update/Delete).
    /// </summary>
    public string? Route { get; init; }

    /// <summary>
    /// Set by <see cref="CrudSynthesizer"/> to the owning entity's name; null for a hand-authored
    /// command. A configured <c>IPersistenceGenerator</c> uses this to know which DbSet/document
    /// type a handler should operate on — a command with no entity link always gets the
    /// placeholder NotImplementedException body, persistence or not.
    /// </summary>
    public string? EntityName { get; init; }

    /// <summary>Pack keys written on this element in the spec (<c>luna-saga/sagas</c>), each value as compact JSON; null for none (docs/plans/024-pattern-packs.md).</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitNull)]
    public Dictionary<string, string>? Extensions { get; set; }
}
