namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobCost.Contracts;

public sealed record GetJobCostResponse(long LabourCents, long PartsCents, long TotalCents);
