namespace NotesService.Application.Features.Notebooks.CreateNotebook;

public sealed record CreateNotebookCommand(string Title, Guid OwnerId);
