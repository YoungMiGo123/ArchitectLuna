
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.CreateNote;

public static class CreateNoteHandler
{
    public static async Task<Result<CreateNoteResult>> Handle(CreateNoteCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Note
        {
            Id = Guid.NewGuid(),
            NotebookId = message.NotebookId,
            Title = message.Title,
            Body = message.Body,
            Pinned = message.Pinned,
        };
        store.Save(entity.Id, entity);
        return Result<CreateNoteResult>.Success(new CreateNoteResult(entity.Id));
        // </architect:region>
    }
}
