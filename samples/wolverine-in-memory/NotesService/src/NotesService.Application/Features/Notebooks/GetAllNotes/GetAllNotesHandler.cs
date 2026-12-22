
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.GetAllNotes;

public static class GetAllNotesHandler
{
    public static async Task<Result<PagedResult<GetAllNotesResult>>> Handle(GetAllNotesQuery message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Note>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllNotesResult(entity.Id, entity.NotebookId, entity.Title, entity.Body, entity.Pinned)).ToList();
        return Result<PagedResult<GetAllNotesResult>>.Success(new PagedResult<GetAllNotesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
