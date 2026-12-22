namespace NotesService.Application.Features.Notebooks.GetAllNotebooks;

public sealed record GetAllNotebooksQuery(int Page = 1, int PageSize = 20);
