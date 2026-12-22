namespace EventsApi.Application.Features.Events.CreateEvent.Contracts;

public sealed record CreateEventRequest(string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
