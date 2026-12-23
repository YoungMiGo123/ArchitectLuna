using AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle;

public static class ListJobsForVehicleMappings
{
    public static ListJobsForVehicleResponse ToResponse(this ListJobsForVehicleResult result) =>
        new(result.Id, result.VehicleId, result.Description, result.Notes, result.BookedFor, result.LabourCents, result.Status, result.CompletedAt, result.MechanicId);
}
