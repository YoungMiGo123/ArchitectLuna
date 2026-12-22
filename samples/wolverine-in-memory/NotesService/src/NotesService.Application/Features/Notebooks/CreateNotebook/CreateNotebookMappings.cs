
using NotesService.Application.Features.Notebooks.CreateNotebook.Contracts;


namespace NotesService.Application.Features.Notebooks.CreateNotebook;

public static class CreateNotebookMappings
{

    public static CreateNotebookCommand ToCommand(this CreateNotebookRequest request) =>
        new(request.Title, request.OwnerId);



    public static CreateNotebookResponse ToResponse(this CreateNotebookResult result) =>
        new(result.Id);

}
