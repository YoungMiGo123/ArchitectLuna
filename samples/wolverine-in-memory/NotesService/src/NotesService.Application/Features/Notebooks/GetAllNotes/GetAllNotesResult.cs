namespace NotesService.Application.Features.Notebooks.GetAllNotes;

public sealed record GetAllNotesResult(Guid Id, Guid NotebookId, string Title, string? Body, bool Pinned);
