using AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts;

public static class GetAllJobPartsMappings
{
    public static GetAllJobPartsResponse ToResponse(this GetAllJobPartsResult result) =>
        new(result.Id, result.ServiceJobId, result.PartId, result.Quantity, result.UnitPriceCents);
}
