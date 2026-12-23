namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobCost;

public sealed record GetJobCostResult(long LabourCents, long PartsCents, long TotalCents);
