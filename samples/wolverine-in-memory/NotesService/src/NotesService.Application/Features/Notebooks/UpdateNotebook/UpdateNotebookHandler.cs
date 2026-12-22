
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.UpdateNotebook;

public static class UpdateNotebookHandler
{
    public static async Task<Result<UpdateNotebookResult>> Handle(UpdateNotebookCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Notebook>(message.Id);
        if (entity is null)
        {
            return Result<UpdateNotebookResult>.Failure(Error.NotFound($"Notebook '{message.Id}' was not found."));
        }

        entity.Title = message.Title;
        entity.OwnerId = message.OwnerId;
        store.Save(entity.Id, entity);
        return Result<UpdateNotebookResult>.Success(new UpdateNotebookResult(entity.Id));
        // </architect:region>
    }
}
