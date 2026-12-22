namespace NotesService.Application.Features.Notebooks.UpdateNote;

public sealed record UpdateNoteCommand(Guid Id, Guid NotebookId, string Title, string? Body, bool Pinned);
