using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.UpdateSession;

public sealed record UpdateSessionCommand(Guid Id, Guid EventId, string Title) : IRequest<Result<UpdateSessionResult>>;
