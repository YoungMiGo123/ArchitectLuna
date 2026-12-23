namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts;

public sealed record GetAllJobPartsResult(Guid Id, Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllJobPartsResult.From(entity));</c>
    /// </summary>
    public static GetAllJobPartsResult From(global::AutoWorkshop.Domain.Entities.JobPart entity) => new(entity.Id, entity.ServiceJobId, entity.PartId, entity.Quantity, entity.UnitPriceCents);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllJobPartsResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.JobPart, GetAllJobPartsResult>> Projection { get; } =
        entity => new GetAllJobPartsResult(entity.Id, entity.ServiceJobId, entity.PartId, entity.Quantity, entity.UnitPriceCents);
}
