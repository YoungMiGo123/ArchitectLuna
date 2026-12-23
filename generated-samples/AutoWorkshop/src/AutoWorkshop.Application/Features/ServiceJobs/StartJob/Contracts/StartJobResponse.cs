namespace AutoWorkshop.Application.Features.ServiceJobs.StartJob.Contracts;

public sealed record StartJobResponse(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId);
