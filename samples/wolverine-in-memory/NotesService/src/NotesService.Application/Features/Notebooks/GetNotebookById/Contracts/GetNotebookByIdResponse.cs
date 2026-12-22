namespace NotesService.Application.Features.Notebooks.GetNotebookById.Contracts;

public sealed record GetNotebookByIdResponse(Guid Id, string Title, Guid OwnerId);
