
using NotesService.Application.Features.Notebooks.GetNoteById.Contracts;


namespace NotesService.Application.Features.Notebooks.GetNoteById;

public static class GetNoteByIdMappings
{


    public static GetNoteByIdResponse ToResponse(this GetNoteByIdResult result) =>
        new(result.Id, result.NotebookId, result.Title, result.Body, result.Pinned);

}
