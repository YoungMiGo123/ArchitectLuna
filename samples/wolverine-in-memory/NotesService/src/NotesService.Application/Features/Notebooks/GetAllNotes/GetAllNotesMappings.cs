
using NotesService.Application.Features.Notebooks.GetAllNotes.Contracts;


namespace NotesService.Application.Features.Notebooks.GetAllNotes;

public static class GetAllNotesMappings
{


    public static GetAllNotesResponse ToResponse(this GetAllNotesResult result) =>
        new(result.Id, result.NotebookId, result.Title, result.Body, result.Pinned);

}
