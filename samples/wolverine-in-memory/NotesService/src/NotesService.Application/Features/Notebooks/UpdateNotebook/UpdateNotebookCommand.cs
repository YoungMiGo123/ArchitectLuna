namespace NotesService.Application.Features.Notebooks.UpdateNotebook;

public sealed record UpdateNotebookCommand(Guid Id, string Title, Guid OwnerId);
