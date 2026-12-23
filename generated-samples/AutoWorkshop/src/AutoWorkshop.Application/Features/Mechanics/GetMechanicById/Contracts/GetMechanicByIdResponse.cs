namespace AutoWorkshop.Application.Features.Mechanics.GetMechanicById.Contracts;

public sealed record GetMechanicByIdResponse(Guid Id, string FullName, long HourlyRateCents);
