using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.DeleteMechanic;

public sealed record DeleteMechanicCommand(Guid Id) : IRequest<Result<DeleteMechanicResult>>;
