using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.GetEventById;

public sealed class GetEventByIdHandler : IRequestHandler<GetEventByIdQuery, Result<GetEventByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetEventByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetEventByIdResult>> Handle(GetEventByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Event>(message.Id);
        if (entity is null)
        {
            return Result<GetEventByIdResult>.Failure(Error.NotFound($"Event '{message.Id}' was not found."));
        }

        return Result<GetEventByIdResult>.Success(new GetEventByIdResult(entity.Id, entity.Title, entity.StartsAt, entity.Venue, entity.Capacity));
        // </architect:region>
    }
}
