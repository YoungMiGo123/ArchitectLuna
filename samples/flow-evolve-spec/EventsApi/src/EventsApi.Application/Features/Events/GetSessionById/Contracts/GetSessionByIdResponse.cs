namespace EventsApi.Application.Features.Events.GetSessionById.Contracts;

public sealed record GetSessionByIdResponse(Guid Id, Guid EventId, string Title);
