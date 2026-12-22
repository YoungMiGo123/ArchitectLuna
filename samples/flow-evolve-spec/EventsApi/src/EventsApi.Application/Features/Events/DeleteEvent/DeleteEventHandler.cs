using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.DeleteEvent;

public sealed class DeleteEventHandler : IRequestHandler<DeleteEventCommand, Result<DeleteEventResult>>
{

    private readonly IInMemoryStore store;

    public DeleteEventHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteEventResult>> Handle(DeleteEventCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Event>(message.Id);
        if (entity is null)
        {
            return Result<DeleteEventResult>.Failure(Error.NotFound($"Event '{message.Id}' was not found."));
        }

        store.Remove<Event>(message.Id);
        return Result<DeleteEventResult>.Success(new DeleteEventResult(message.Id));
        // </architect:region>
    }
}
