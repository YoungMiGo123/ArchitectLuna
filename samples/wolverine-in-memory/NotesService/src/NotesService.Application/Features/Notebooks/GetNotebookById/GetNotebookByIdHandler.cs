
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.GetNotebookById;

public static class GetNotebookByIdHandler
{
    public static async Task<Result<GetNotebookByIdResult>> Handle(GetNotebookByIdQuery message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Notebook>(message.Id);
        if (entity is null)
        {
            return Result<GetNotebookByIdResult>.Failure(Error.NotFound($"Notebook '{message.Id}' was not found."));
        }

        return Result<GetNotebookByIdResult>.Success(new GetNotebookByIdResult(entity.Id, entity.Title, entity.OwnerId));
        // </architect:region>
    }
}
