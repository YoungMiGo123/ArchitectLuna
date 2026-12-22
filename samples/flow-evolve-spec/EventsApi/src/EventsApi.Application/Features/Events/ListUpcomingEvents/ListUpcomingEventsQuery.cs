using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.ListUpcomingEvents;

public sealed record ListUpcomingEventsQuery(DateOnly From) : IRequest<Result<ListUpcomingEventsResult>>;
