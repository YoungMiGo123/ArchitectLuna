namespace AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians;

public sealed record GetAllTechniciansResult(Guid Id, string FullName, long HourlyRateCents)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllTechniciansResult.From(entity));</c>
    /// </summary>
    public static GetAllTechniciansResult From(global::AutoWorkshop.Domain.Entities.Technician entity) => new(entity.Id, entity.FullName, entity.HourlyRateCents);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllTechniciansResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Technician, GetAllTechniciansResult>> Projection { get; } =
        entity => new GetAllTechniciansResult(entity.Id, entity.FullName, entity.HourlyRateCents);
}
