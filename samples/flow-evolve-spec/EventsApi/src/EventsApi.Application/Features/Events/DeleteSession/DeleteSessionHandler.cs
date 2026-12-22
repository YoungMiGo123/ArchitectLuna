using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.DeleteSession;

public sealed class DeleteSessionHandler : IRequestHandler<DeleteSessionCommand, Result<DeleteSessionResult>>
{

    private readonly IInMemoryStore store;

    public DeleteSessionHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteSessionResult>> Handle(DeleteSessionCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Session>(message.Id);
        if (entity is null)
        {
            return Result<DeleteSessionResult>.Failure(Error.NotFound($"Session '{message.Id}' was not found."));
        }

        store.Remove<Session>(message.Id);
        return Result<DeleteSessionResult>.Success(new DeleteSessionResult(message.Id));
        // </architect:region>
    }
}
