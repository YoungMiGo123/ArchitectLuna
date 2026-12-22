namespace EventsApi.Application.Features.Events.UpdateEvent.Contracts;

public sealed record UpdateEventRequest(string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
