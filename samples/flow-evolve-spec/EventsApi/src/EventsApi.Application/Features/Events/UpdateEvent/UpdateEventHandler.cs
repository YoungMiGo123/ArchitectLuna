using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.UpdateEvent;

public sealed class UpdateEventHandler : IRequestHandler<UpdateEventCommand, Result<UpdateEventResult>>
{

    private readonly IInMemoryStore store;

    public UpdateEventHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateEventResult>> Handle(UpdateEventCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Event>(message.Id);
        if (entity is null)
        {
            return Result<UpdateEventResult>.Failure(Error.NotFound($"Event '{message.Id}' was not found."));
        }

        entity.Title = message.Title;
        entity.StartsAt = message.StartsAt;
        entity.Venue = message.Venue;
        entity.Capacity = message.Capacity;
        store.Save(entity.Id, entity);
        return Result<UpdateEventResult>.Success(new UpdateEventResult(entity.Id));
        // </architect:region>
    }
}
