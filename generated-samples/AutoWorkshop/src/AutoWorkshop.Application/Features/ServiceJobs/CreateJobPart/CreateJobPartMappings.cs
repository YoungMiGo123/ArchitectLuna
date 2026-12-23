using AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart;

public static class CreateJobPartMappings
{
    public static CreateJobPartCommand ToCommand(this CreateJobPartRequest request) =>
        new(request.ServiceJobId, request.PartId, request.Quantity, request.UnitPriceCents);

    public static CreateJobPartResponse ToResponse(this CreateJobPartResult result) =>
        new(result.Id);
}
