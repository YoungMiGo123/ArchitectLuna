namespace NotesService.Application.Features.Notebooks.UpdateNote.Contracts;

public sealed record UpdateNoteRequest(Guid NotebookId, string Title, string? Body, bool Pinned);
