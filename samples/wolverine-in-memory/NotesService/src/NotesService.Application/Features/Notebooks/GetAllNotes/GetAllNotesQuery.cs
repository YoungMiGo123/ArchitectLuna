namespace NotesService.Application.Features.Notebooks.GetAllNotes;

public sealed record GetAllNotesQuery(int Page = 1, int PageSize = 20);
