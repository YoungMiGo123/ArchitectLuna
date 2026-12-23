namespace AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob.Contracts;

public sealed record CreateServiceJobRequest(Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, Guid? MechanicId);
