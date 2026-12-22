namespace NotesService.Application.Features.Notebooks.CreateNote;

public sealed record CreateNoteCommand(Guid NotebookId, string Title, string? Body, bool Pinned);
