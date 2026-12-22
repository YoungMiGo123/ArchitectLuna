namespace EventsApi.Application.Features.Events.GetAllEvents.Contracts;

public sealed record GetAllEventsResponse(Guid Id, string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
