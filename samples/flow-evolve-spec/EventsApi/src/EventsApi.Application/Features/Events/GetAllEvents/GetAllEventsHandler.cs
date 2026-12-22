using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Events.GetAllEvents;

public sealed class GetAllEventsHandler : IRequestHandler<GetAllEventsQuery, Result<PagedResult<GetAllEventsResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllEventsHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllEventsResult>>> Handle(GetAllEventsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Event>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllEventsResult(entity.Id, entity.Title, entity.StartsAt, entity.Venue, entity.Capacity)).ToList();
        return Result<PagedResult<GetAllEventsResult>>.Success(new PagedResult<GetAllEventsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
