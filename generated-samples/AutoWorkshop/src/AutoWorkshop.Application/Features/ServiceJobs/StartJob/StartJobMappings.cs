using AutoWorkshop.Application.Features.ServiceJobs.StartJob.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.StartJob;

public static class StartJobMappings
{
    public static StartJobResponse ToResponse(this StartJobResult result) =>
        new(result.Id, result.VehicleId, result.Description, result.Notes, result.BookedFor, result.LabourCents, result.Status, result.CompletedAt, result.MechanicId);
}
