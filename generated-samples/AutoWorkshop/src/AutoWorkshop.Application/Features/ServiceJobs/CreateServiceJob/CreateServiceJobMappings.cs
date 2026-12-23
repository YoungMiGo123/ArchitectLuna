using AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob;

public static class CreateServiceJobMappings
{
    public static CreateServiceJobCommand ToCommand(this CreateServiceJobRequest request) =>
        new(request.VehicleId, request.Description, request.Notes, request.BookedFor, request.LabourCents, request.MechanicId);

    public static CreateServiceJobResponse ToResponse(this CreateServiceJobResult result) =>
        new(result.Id);
}
