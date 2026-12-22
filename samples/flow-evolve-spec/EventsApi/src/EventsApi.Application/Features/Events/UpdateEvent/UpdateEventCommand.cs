using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.UpdateEvent;

public sealed record UpdateEventCommand(Guid Id, string Title, DateTimeOffset StartsAt, string Venue, int Capacity) : IRequest<Result<UpdateEventResult>>;
