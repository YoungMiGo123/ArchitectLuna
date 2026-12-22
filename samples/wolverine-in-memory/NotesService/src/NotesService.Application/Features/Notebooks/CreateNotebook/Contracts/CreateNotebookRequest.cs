namespace NotesService.Application.Features.Notebooks.CreateNotebook.Contracts;

public sealed record CreateNotebookRequest(string Title, Guid OwnerId);
