namespace EventsApi.Application.Features.Events.CreateSession.Contracts;

public sealed record CreateSessionRequest(Guid EventId, string Title);
