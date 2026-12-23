namespace AutoWorkshop.Application.Features.Mechanics.GetMechanicById;

public sealed record GetMechanicByIdResult(Guid Id, string FullName, long HourlyRateCents)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetMechanicByIdResult.From(entity));</c>
    /// </summary>
    public static GetMechanicByIdResult From(global::AutoWorkshop.Domain.Entities.Mechanic entity) => new(entity.Id, entity.FullName, entity.HourlyRateCents);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetMechanicByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Mechanic, GetMechanicByIdResult>> Projection { get; } =
        entity => new GetMechanicByIdResult(entity.Id, entity.FullName, entity.HourlyRateCents);
}
