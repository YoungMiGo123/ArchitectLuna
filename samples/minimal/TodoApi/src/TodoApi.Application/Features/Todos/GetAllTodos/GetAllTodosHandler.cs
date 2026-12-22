using Mediator;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Persistence;
using TodoApi.Domain.Entities;


namespace TodoApi.Application.Features.Todos.GetAllTodos;

public sealed class GetAllTodosHandler : IRequestHandler<GetAllTodosQuery, Result<PagedResult<GetAllTodosResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllTodosHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllTodosResult>>> Handle(GetAllTodosQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Todo>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllTodosResult(entity.Id, entity.Title, entity.Done)).ToList();
        return Result<PagedResult<GetAllTodosResult>>.Success(new PagedResult<GetAllTodosResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
