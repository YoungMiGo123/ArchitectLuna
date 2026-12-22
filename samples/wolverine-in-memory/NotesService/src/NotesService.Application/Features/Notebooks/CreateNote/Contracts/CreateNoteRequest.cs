namespace NotesService.Application.Features.Notebooks.CreateNote.Contracts;

public sealed record CreateNoteRequest(Guid NotebookId, string Title, string? Body, bool Pinned);
