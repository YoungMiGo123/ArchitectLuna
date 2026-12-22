using EventsApi.Domain.Common;

namespace EventsApi.Domain.Entities;

public sealed class Event : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public DateTimeOffset StartsAt { get; set; }

    public string Venue { get; set; } = string.Empty;

    public int Capacity { get; set; }
}
