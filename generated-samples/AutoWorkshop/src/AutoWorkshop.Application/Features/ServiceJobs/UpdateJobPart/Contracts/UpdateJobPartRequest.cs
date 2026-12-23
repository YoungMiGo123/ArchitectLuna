namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart.Contracts;

public sealed record UpdateJobPartRequest(Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents);
