using EventsApi.Domain.Common;

namespace EventsApi.Domain.Entities;

public sealed class Session : BaseEntity
{
    public Guid EventId { get; set; }

    public string Title { get; set; } = string.Empty;
}
