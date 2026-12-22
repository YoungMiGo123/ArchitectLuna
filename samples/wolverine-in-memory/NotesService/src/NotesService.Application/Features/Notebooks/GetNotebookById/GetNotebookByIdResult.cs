namespace NotesService.Application.Features.Notebooks.GetNotebookById;

public sealed record GetNotebookByIdResult(Guid Id, string Title, Guid OwnerId);
