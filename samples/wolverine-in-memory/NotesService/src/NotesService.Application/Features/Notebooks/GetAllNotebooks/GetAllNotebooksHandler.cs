
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.GetAllNotebooks;

public static class GetAllNotebooksHandler
{
    public static async Task<Result<PagedResult<GetAllNotebooksResult>>> Handle(GetAllNotebooksQuery message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Notebook>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllNotebooksResult(entity.Id, entity.Title, entity.OwnerId)).ToList();
        return Result<PagedResult<GetAllNotebooksResult>>.Success(new PagedResult<GetAllNotebooksResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
