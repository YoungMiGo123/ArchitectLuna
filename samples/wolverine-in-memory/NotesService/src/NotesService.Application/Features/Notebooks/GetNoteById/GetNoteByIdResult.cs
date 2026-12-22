namespace NotesService.Application.Features.Notebooks.GetNoteById;

public sealed record GetNoteByIdResult(Guid Id, Guid NotebookId, string Title, string? Body, bool Pinned);
