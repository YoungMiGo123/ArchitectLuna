using AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart;

public static class UpdateJobPartMappings
{
    public static UpdateJobPartCommand ToCommand(this UpdateJobPartRequest request, Guid id) =>
        new(id, request.ServiceJobId, request.PartId, request.Quantity, request.UnitPriceCents);

    public static UpdateJobPartResponse ToResponse(this UpdateJobPartResult result) =>
        new(result.Id);
}
