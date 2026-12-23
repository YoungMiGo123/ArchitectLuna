namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts.Contracts;

public sealed record GetAllJobPartsResponse(Guid Id, Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents);
