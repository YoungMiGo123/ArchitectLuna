
using NotesService.Application.Common.Results;
using NotesService.Application.Persistence;
using NotesService.Domain.Entities;


namespace NotesService.Application.Features.Notebooks.CreateNotebook;

public static class CreateNotebookHandler
{
    public static async Task<Result<CreateNotebookResult>> Handle(CreateNotebookCommand message, IInMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Notebook
        {
            Id = Guid.NewGuid(),
            Title = message.Title,
            OwnerId = message.OwnerId,
        };
        store.Save(entity.Id, entity);
        return Result<CreateNotebookResult>.Success(new CreateNotebookResult(entity.Id));
        // </architect:region>
    }
}
