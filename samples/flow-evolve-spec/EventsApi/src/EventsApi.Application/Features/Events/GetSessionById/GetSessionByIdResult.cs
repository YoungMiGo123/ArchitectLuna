namespace EventsApi.Application.Features.Events.GetSessionById;

public sealed record GetSessionByIdResult(Guid Id, Guid EventId, string Title);
