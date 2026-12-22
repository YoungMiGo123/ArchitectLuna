namespace EventsApi.Application.Features.Events.GetAllEvents;

public sealed record GetAllEventsResult(Guid Id, string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
