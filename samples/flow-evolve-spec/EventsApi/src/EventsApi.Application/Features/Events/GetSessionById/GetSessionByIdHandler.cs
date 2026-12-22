using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.GetSessionById;

public sealed class GetSessionByIdHandler : IRequestHandler<GetSessionByIdQuery, Result<GetSessionByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetSessionByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetSessionByIdResult>> Handle(GetSessionByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Session>(message.Id);
        if (entity is null)
        {
            return Result<GetSessionByIdResult>.Failure(Error.NotFound($"Session '{message.Id}' was not found."));
        }

        return Result<GetSessionByIdResult>.Success(new GetSessionByIdResult(entity.Id, entity.EventId, entity.Title));
        // </architect:region>
    }
}
