namespace AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart.Contracts;

public sealed record CreateJobPartRequest(Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents);
