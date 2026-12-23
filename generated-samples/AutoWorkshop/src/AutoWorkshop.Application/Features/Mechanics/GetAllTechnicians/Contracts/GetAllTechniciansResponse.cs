namespace AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians.Contracts;

public sealed record GetAllTechniciansResponse(Guid Id, string FullName, long HourlyRateCents);
