using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.GetMechanicById;

public sealed record GetMechanicByIdQuery(Guid Id) : IRequest<Result<GetMechanicByIdResult>>;
