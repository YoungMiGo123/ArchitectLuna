using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateMechanic;

public sealed record UpdateMechanicCommand(Guid Id, string FullName, long HourlyRateCents) : IRequest<Result<UpdateMechanicResult>>;
