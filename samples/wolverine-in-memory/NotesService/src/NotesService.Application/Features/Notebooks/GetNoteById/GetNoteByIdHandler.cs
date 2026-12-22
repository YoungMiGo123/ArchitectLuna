
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.GetNoteById;

public static class GetNoteByIdHandler
{
    public static async Task<Result<GetNoteByIdResult>> Handle(GetNoteByIdQuery message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Note>(message.Id);
        if (entity is null)
        {
            return Result<GetNoteByIdResult>.Failure(Error.NotFound($"Note '{message.Id}' was not found."));
        }

        return Result<GetNoteByIdResult>.Success(new GetNoteByIdResult(entity.Id, entity.NotebookId, entity.Title, entity.Body, entity.Pinned));
        // </architect:region>
    }
}
