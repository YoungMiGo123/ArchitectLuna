namespace AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle.Contracts;

public sealed record ListJobsForVehicleResponse(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId);
