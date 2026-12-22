using TodoApi.Domain.Common;

namespace TodoApi.Domain.Entities;

public sealed class Todo : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public bool Done { get; set; }
}
