using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.GetEventById;

public sealed record GetEventByIdQuery(Guid Id) : IRequest<Result<GetEventByIdResult>>;
