using AutoWorkshop.Application.Features.ServiceJobs.CompleteJob.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.CompleteJob;

public static class CompleteJobMappings
{
    public static CompleteJobResponse ToResponse(this CompleteJobResult result) =>
        new(result.Id, result.VehicleId, result.Description, result.Notes, result.BookedFor, result.LabourCents, result.Status, result.CompletedAt, result.MechanicId);
}
