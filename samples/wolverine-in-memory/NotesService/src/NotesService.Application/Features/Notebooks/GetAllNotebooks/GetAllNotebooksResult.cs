namespace NotesService.Application.Features.Notebooks.GetAllNotebooks;

public sealed record GetAllNotebooksResult(Guid Id, string Title, Guid OwnerId);
