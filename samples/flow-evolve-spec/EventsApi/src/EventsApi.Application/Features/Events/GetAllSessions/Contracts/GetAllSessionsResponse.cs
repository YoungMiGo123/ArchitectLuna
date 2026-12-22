namespace EventsApi.Application.Features.Events.GetAllSessions.Contracts;

public sealed record GetAllSessionsResponse(Guid Id, Guid EventId, string Title);
