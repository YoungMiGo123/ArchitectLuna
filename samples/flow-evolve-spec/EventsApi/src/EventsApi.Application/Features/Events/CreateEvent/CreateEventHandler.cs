using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.CreateEvent;

public sealed class CreateEventHandler : IRequestHandler<CreateEventCommand, Result<CreateEventResult>>
{

    private readonly IInMemoryStore store;

    public CreateEventHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateEventResult>> Handle(CreateEventCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Event
        {
            Id = Guid.NewGuid(),
            Title = message.Title,
            StartsAt = message.StartsAt,
            Venue = message.Venue,
            Capacity = message.Capacity,
        };
        store.Save(entity.Id, entity);
        return Result<CreateEventResult>.Success(new CreateEventResult(entity.Id));
        // </architect:region>
    }
}
