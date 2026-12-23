namespace AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById;

public sealed record GetServiceJobByIdResult(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetServiceJobByIdResult.From(entity));</c>
    /// </summary>
    public static GetServiceJobByIdResult From(global::AutoWorkshop.Domain.Entities.ServiceJob entity) => new(entity.Id, entity.VehicleId, entity.Description, entity.Notes, entity.BookedFor, entity.LabourCents, entity.Status, entity.CompletedAt, entity.MechanicId);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetServiceJobByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.ServiceJob, GetServiceJobByIdResult>> Projection { get; } =
        entity => new GetServiceJobByIdResult(entity.Id, entity.VehicleId, entity.Description, entity.Notes, entity.BookedFor, entity.LabourCents, entity.Status, entity.CompletedAt, entity.MechanicId);
}
