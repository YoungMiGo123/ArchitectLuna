using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The entity a result record can be built from: an operation that <c>returns</c> an entity, and the
/// GetById/GetAll an entity's CRUD gets. Its result record then carries <c>From(entity)</c> and a
/// <c>Projection</c> expression, regenerated with the entity, so a hand-written handler that uses them
/// keeps compiling when fields are added, removed or reordered (docs/plans/017).
/// </summary>
public static class ResultFactory
{
    /// <summary>The entity's full type name (<c>global::...Entities.Vehicle</c>), or null when the result isn't one entity's fields.</summary>
    public static string? EntityType(GenerationContext context, string? returns, string? crudEntity, IReadOnlyList<ParamModel> resultFields)
    {
        var name = returns ?? crudEntity;
        if (context.EntityTypeNamespace is null || name is null || resultFields.Count == 0)
        {
            return null;
        }

        var entity = context.Entities.Select(e => e.Entity).FirstOrDefault(e => e.Name == name);
        if (entity is null)
        {
            return null;
        }

        // Only when the result is exactly the entity's Id and fields, in its order.
        var expected = new[] { "Id" }.Concat(entity.Fields.Select(f => f.Name));
        return resultFields.Select(f => f.Name).SequenceEqual(expected, StringComparer.Ordinal)
            ? $"global::{context.EntityTypeNamespace}.{entity.Name}"
            : null;
    }

    /// <summary>The constructor arguments that copy an entity called <c>entity</c> into the result.</summary>
    public static string Arguments(IEnumerable<ParamModel> resultFields) =>
        string.Join(", ", resultFields.Select(f => $"entity.{f.Name}"));
}
