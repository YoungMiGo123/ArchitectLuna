namespace AutoWorkshop.Application.Features.Mechanics.GetAllMechanics.Contracts;

public sealed record GetAllMechanicsResponse(Guid Id, string FullName, long HourlyRateCents);
