namespace AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById.Contracts;

public sealed record GetServiceJobByIdResponse(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId);
