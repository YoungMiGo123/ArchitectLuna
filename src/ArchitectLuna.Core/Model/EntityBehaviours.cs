namespace ArchitectLuna.Core.Model;

/// <summary>
/// The common behaviours an entity can opt into (docs/plans/013-db-factory-entity-interfaces-formatting.md).
/// Each one is an interface the generated entity implements, with the properties it brings; the
/// persistence layer fills them in on save.
/// </summary>
public static class EntityBehaviours
{
    public const string SoftDelete = "softDelete";

    public sealed record Behaviour(string Name, string Interface, IReadOnlyList<(string Type, string Name)> Properties);

    public static readonly IReadOnlyList<Behaviour> All = new Behaviour[]
    {
        new("audit", "IAudit", new[] { ("DateTime", "CreatedAt"), ("string?", "CreatedBy"), ("DateTime?", "UpdatedAt"), ("string?", "UpdatedBy") }),
        new("correlation", "ICorrelation", new[] { ("string?", "CorrelationId") }),
        new(SoftDelete, "ISoftDelete", new[] { ("bool", "IsDeleted") }),
    };

    public static readonly IReadOnlyList<string> Names = All.Select(b => b.Name).ToList();

    /// <summary>Used when an entity doesn't say. Soft delete changes what DELETE does, so it is opt-in.</summary>
    public static readonly IReadOnlyList<string> Default = new[] { "audit", "correlation" };

    /// <summary>The entity's behaviours, in a fixed order whatever order they were written in.</summary>
    public static IReadOnlyList<Behaviour> Of(EntityModel entity) =>
        All.Where(b => (entity.Behaviours ?? Default).Contains(b.Name)).ToList();

    public static bool IsSoftDeleted(EntityModel entity) => Of(entity).Any(b => b.Name == SoftDelete);
}
