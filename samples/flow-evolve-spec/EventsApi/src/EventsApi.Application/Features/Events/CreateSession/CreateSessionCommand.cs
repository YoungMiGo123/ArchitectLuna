using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.CreateSession;

public sealed record CreateSessionCommand(Guid EventId, string Title) : IRequest<Result<CreateSessionResult>>;
