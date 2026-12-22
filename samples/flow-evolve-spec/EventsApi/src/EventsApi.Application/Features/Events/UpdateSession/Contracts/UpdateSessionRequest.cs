namespace EventsApi.Application.Features.Events.UpdateSession.Contracts;

public sealed record UpdateSessionRequest(Guid EventId, string Title);
