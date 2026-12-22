using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.CreateEvent;

public sealed record CreateEventCommand(string Title, DateTimeOffset StartsAt, string Venue, int Capacity) : IRequest<Result<CreateEventResult>>;
