using AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob;

public static class UpdateServiceJobMappings
{
    public static UpdateServiceJobCommand ToCommand(this UpdateServiceJobRequest request, Guid id) =>
        new(id, request.VehicleId, request.Description, request.Notes, request.BookedFor, request.LabourCents, request.MechanicId);

    public static UpdateServiceJobResponse ToResponse(this UpdateServiceJobResult result) =>
        new(result.Id);
}
