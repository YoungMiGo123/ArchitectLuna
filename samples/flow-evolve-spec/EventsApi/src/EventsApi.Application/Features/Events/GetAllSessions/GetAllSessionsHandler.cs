using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.GetAllSessions;

public sealed class GetAllSessionsHandler : IRequestHandler<GetAllSessionsQuery, Result<PagedResult<GetAllSessionsResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllSessionsHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllSessionsResult>>> Handle(GetAllSessionsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Session>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllSessionsResult(entity.Id, entity.EventId, entity.Title)).ToList();
        return Result<PagedResult<GetAllSessionsResult>>.Success(new PagedResult<GetAllSessionsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
