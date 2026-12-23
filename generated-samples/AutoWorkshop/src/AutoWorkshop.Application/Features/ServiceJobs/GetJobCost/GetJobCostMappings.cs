using AutoWorkshop.Application.Features.ServiceJobs.GetJobCost.Contracts;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobCost;

public static class GetJobCostMappings
{
    public static GetJobCostResponse ToResponse(this GetJobCostResult result) =>
        new(result.LabourCents, result.PartsCents, result.TotalCents);
}
