namespace AutoWorkshop.Application.Features.Mechanics.GetTechnicianById.Contracts;

public sealed record GetTechnicianByIdResponse(Guid Id, string FullName, long HourlyRateCents);
