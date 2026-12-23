namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs.Contracts;

public sealed record GetAllServiceJobsResponse(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status, DateTimeOffset? CompletedAt, Guid? MechanicId);
