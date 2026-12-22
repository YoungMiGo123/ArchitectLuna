namespace NotesService.Application.Features.Notebooks.GetAllNotebooks.Contracts;

public sealed record GetAllNotebooksResponse(Guid Id, string Title, Guid OwnerId);
