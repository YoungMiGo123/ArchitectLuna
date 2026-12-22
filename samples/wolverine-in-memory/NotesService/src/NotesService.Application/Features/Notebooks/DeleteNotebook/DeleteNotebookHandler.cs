
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.DeleteNotebook;

public static class DeleteNotebookHandler
{
    public static async Task<Result<DeleteNotebookResult>> Handle(DeleteNotebookCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Notebook>(message.Id);
        if (entity is null)
        {
            return Result<DeleteNotebookResult>.Failure(Error.NotFound($"Notebook '{message.Id}' was not found."));
        }

        store.Remove<Notebook>(message.Id);
        return Result<DeleteNotebookResult>.Success(new DeleteNotebookResult(message.Id));
        // </architect:region>
    }
}
