
using NotesService.Application.Features.Notebooks.CreateNote.Contracts;


namespace NotesService.Application.Features.Notebooks.CreateNote;

public static class CreateNoteMappings
{

    public static CreateNoteCommand ToCommand(this CreateNoteRequest request) =>
        new(request.NotebookId, request.Title, request.Body, request.Pinned);



    public static CreateNoteResponse ToResponse(this CreateNoteResult result) =>
        new(result.Id);

}
