using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.UpdateSession;

public sealed class UpdateSessionHandler : IRequestHandler<UpdateSessionCommand, Result<UpdateSessionResult>>
{

    private readonly IInMemoryStore store;

    public UpdateSessionHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateSessionResult>> Handle(UpdateSessionCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Session>(message.Id);
        if (entity is null)
        {
            return Result<UpdateSessionResult>.Failure(Error.NotFound($"Session '{message.Id}' was not found."));
        }

        entity.EventId = message.EventId;
        entity.Title = message.Title;
        store.Save(entity.Id, entity);
        return Result<UpdateSessionResult>.Success(new UpdateSessionResult(entity.Id));
        // </architect:region>
    }
}
