using AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById;

public static class GetServiceJobByIdMappings
{
    public static GetServiceJobByIdResponse ToResponse(this GetServiceJobByIdResult result) =>
        new(result.Id, result.VehicleId, result.Description, result.Notes, result.BookedFor, result.LabourCents, result.Status, result.CompletedAt, result.MechanicId);
}
