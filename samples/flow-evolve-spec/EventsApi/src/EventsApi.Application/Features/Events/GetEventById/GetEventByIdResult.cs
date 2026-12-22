namespace EventsApi.Application.Features.Events.GetEventById;

public sealed record GetEventByIdResult(Guid Id, string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
