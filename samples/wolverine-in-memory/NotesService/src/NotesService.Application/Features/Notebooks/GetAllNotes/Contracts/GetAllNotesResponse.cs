namespace NotesService.Application.Features.Notebooks.GetAllNotes.Contracts;

public sealed record GetAllNotesResponse(Guid Id, Guid NotebookId, string Title, string? Body, bool Pinned);
