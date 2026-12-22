
using NotesService.Application.Features.Notebooks.GetNotebookById.Contracts;


namespace NotesService.Application.Features.Notebooks.GetNotebookById;

public static class GetNotebookByIdMappings
{


    public static GetNotebookByIdResponse ToResponse(this GetNotebookByIdResult result) =>
        new(result.Id, result.Title, result.OwnerId);

}
