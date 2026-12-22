namespace NotesService.Application.Features.Notebooks.UpdateNotebook.Contracts;

public sealed record UpdateNotebookRequest(string Title, Guid OwnerId);
