
using NotesService.Application.Features.Notebooks.UpdateNotebook.Contracts;


namespace NotesService.Application.Features.Notebooks.UpdateNotebook;

public static class UpdateNotebookMappings
{

    public static UpdateNotebookCommand ToCommand(this UpdateNotebookRequest request, Guid id) =>
        new(id, request.Title, request.OwnerId);



    public static UpdateNotebookResponse ToResponse(this UpdateNotebookResult result) =>
        new(result.Id);

}
