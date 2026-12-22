namespace NotesService.Application.Features.Notebooks.GetNoteById.Contracts;

public sealed record GetNoteByIdResponse(Guid Id, Guid NotebookId, string Title, string? Body, bool Pinned);
