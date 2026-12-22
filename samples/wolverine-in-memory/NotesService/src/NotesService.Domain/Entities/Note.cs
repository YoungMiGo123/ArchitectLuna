using NotesService.Domain.Common;

namespace NotesService.Domain.Entities;

public sealed class Note : BaseEntity
{
    public Guid NotebookId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Body { get; set; }

    public bool Pinned { get; set; }
}
