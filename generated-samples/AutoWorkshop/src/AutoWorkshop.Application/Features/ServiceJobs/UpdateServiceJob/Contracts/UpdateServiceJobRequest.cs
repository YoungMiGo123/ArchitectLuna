namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob.Contracts;

public sealed record UpdateServiceJobRequest(Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, Guid? MechanicId);
