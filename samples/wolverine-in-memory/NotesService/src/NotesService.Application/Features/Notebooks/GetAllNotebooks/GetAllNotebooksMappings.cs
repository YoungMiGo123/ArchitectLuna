
using NotesService.Application.Features.Notebooks.GetAllNotebooks.Contracts;


namespace NotesService.Application.Features.Notebooks.GetAllNotebooks;

public static class GetAllNotebooksMappings
{


    public static GetAllNotebooksResponse ToResponse(this GetAllNotebooksResult result) =>
        new(result.Id, result.Title, result.OwnerId);

}
