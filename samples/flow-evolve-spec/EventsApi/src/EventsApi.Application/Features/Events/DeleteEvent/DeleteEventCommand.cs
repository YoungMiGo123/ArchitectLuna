using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.DeleteEvent;

public sealed record DeleteEventCommand(Guid Id) : IRequest<Result<DeleteEventResult>>;
