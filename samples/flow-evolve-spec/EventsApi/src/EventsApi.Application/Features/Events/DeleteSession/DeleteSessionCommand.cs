using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.DeleteSession;

public sealed record DeleteSessionCommand(Guid Id) : IRequest<Result<DeleteSessionResult>>;
