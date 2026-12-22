using NotesService.Domain.Common;

namespace NotesService.Domain.Entities;

public sealed class Notebook : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }
}
