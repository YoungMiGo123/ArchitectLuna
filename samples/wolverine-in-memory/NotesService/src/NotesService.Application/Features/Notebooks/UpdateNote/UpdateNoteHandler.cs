
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.UpdateNote;

public static class UpdateNoteHandler
{
    public static async Task<Result<UpdateNoteResult>> Handle(UpdateNoteCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Note>(message.Id);
        if (entity is null)
        {
            return Result<UpdateNoteResult>.Failure(Error.NotFound($"Note '{message.Id}' was not found."));
        }

        entity.NotebookId = message.NotebookId;
        entity.Title = message.Title;
        entity.Body = message.Body;
        entity.Pinned = message.Pinned;
        store.Save(entity.Id, entity);
        return Result<UpdateNoteResult>.Success(new UpdateNoteResult(entity.Id));
        // </architect:region>
    }
}
