using AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs;

public static class GetAllServiceJobsMappings
{
    public static GetAllServiceJobsResponse ToResponse(this GetAllServiceJobsResult result) =>
        new(result.Id, result.VehicleId, result.Description, result.Notes, result.BookedFor, result.LabourCents, result.Status, result.CompletedAt, result.MechanicId);
}
