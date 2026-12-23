using AutoWorkshop.Application.Features.ServiceJobs.GetJobPartById.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobPartById;

public static class GetJobPartByIdMappings
{
    public static GetJobPartByIdResponse ToResponse(this GetJobPartByIdResult result) =>
        new(result.Id, result.ServiceJobId, result.PartId, result.Quantity, result.UnitPriceCents);
}
