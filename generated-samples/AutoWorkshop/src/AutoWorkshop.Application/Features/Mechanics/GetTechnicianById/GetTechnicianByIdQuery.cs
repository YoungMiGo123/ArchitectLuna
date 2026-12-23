using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.GetTechnicianById;

public sealed record GetTechnicianByIdQuery(Guid Id) : IRequest<Result<GetTechnicianByIdResult>>;
