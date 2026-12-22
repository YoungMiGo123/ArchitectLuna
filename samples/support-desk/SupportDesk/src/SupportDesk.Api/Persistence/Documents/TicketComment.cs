using SupportDesk.Persistence.Common;

namespace SupportDesk.Persistence.Documents;

public sealed class TicketComment : BaseEntity
{
    public Guid TicketId { get; set; }

    public Guid AuthorId { get; set; }

    public string Body { get; set; } = string.Empty;

    public bool IsInternal { get; set; }
}
