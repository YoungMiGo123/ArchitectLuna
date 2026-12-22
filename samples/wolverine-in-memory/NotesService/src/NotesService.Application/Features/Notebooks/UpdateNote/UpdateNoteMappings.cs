
using NotesService.Application.Features.Notebooks.UpdateNote.Contracts;


namespace NotesService.Application.Features.Notebooks.UpdateNote;

public static class UpdateNoteMappings
{

    public static UpdateNoteCommand ToCommand(this UpdateNoteRequest request, Guid id) =>
        new(id, request.NotebookId, request.Title, request.Body, request.Pinned);



    public static UpdateNoteResponse ToResponse(this UpdateNoteResult result) =>
        new(result.Id);

}
