using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.CreateMechanic;

public sealed record CreateMechanicCommand(string FullName, long HourlyRateCents) : IRequest<Result<CreateMechanicResult>>;
