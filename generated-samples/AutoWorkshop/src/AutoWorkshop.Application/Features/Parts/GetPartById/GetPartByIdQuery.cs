using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Parts.GetPartById;

public sealed record GetPartByIdQuery(Guid Id) : IRequest<Result<GetPartByIdResult>>;
