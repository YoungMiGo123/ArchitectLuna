using SupportDesk.Persistence.Common;

namespace SupportDesk.Persistence.Documents;

public sealed class Ticket : BaseEntity
{
    public string Subject { get; set; } = string.Empty;

    public string RequesterEmail { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public Guid? AssignedAgentId { get; set; }

    public DateTimeOffset OpenedAt { get; set; }
}
