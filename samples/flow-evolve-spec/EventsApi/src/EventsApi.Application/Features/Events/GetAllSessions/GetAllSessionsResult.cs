namespace EventsApi.Application.Features.Events.GetAllSessions;

public sealed record GetAllSessionsResult(Guid Id, Guid EventId, string Title);
