namespace ArchitectLuna.Core.Model;

public sealed class FeatureModel
{
    public required string Name { get; init; }

    /// <summary>
    /// The module (bounded context) this feature belongs to, or null for none. A module's code goes
    /// under <c>Modules/{Module}/</c> of every project, its routes under <c>/api/{module}/</c>, and
    /// (EF Core) its tables in a <c>{module}</c> database schema — see
    /// docs/plans/011-modules-split-specs-wolverine-db.md.
    /// </summary>
    public string? Module { get; init; }

    public List<EntityModel> Entities { get; init; } = new();

    public List<CommandModel> Commands { get; init; } = new();

    public List<QueryModel> Queries { get; init; } = new();
}
