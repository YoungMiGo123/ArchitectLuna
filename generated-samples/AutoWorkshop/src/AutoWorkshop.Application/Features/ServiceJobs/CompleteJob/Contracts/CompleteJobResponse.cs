namespace AutoWorkshop.Application.Features.ServiceJobs.CompleteJob.Contracts;

public sealed record CompleteJobResponse(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId);
