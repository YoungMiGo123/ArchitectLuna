using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.CreateSession;

public sealed class CreateSessionHandler : IRequestHandler<CreateSessionCommand, Result<CreateSessionResult>>
{

    private readonly IInMemoryStore store;

    public CreateSessionHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateSessionResult>> Handle(CreateSessionCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Session
        {
            Id = Guid.NewGuid(),
            EventId = message.EventId,
            Title = message.Title,
        };
        store.Save(entity.Id, entity);
        return Result<CreateSessionResult>.Success(new CreateSessionResult(entity.Id));
        // </architect:region>
    }
}
