
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.DeleteNote;

public static class DeleteNoteHandler
{
    public static async Task<Result<DeleteNoteResult>> Handle(DeleteNoteCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Note>(message.Id);
        if (entity is null)
        {
            return Result<DeleteNoteResult>.Failure(Error.NotFound($"Note '{message.Id}' was not found."));
        }

        store.Remove<Note>(message.Id);
        return Result<DeleteNoteResult>.Success(new DeleteNoteResult(message.Id));
        // </architect:region>
    }
}
