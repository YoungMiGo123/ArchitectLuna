using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.GetSessionById;

public sealed record GetSessionByIdQuery(Guid Id) : IRequest<Result<GetSessionByIdResult>>;
