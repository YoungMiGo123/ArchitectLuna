namespace EventsApi.Application.Features.Events.GetEventById.Contracts;

public sealed record GetEventByIdResponse(Guid Id, string Title, DateTimeOffset StartsAt, string Venue, int Capacity);
