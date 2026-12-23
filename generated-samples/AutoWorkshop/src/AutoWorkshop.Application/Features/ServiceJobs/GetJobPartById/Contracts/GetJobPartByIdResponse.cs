namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobPartById.Contracts;

public sealed record GetJobPartByIdResponse(Guid Id, Guid ServiceJobId, Guid PartId, int Quantity, long UnitPriceCents);
