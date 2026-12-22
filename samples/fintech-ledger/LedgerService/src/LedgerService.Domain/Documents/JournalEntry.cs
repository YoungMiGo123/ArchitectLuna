using LedgerService.Domain.Common;

namespace LedgerService.Domain.Documents;

public sealed class JournalEntry : BaseEntity
{
    public string Reference { get; set; } = string.Empty;

    public DateTimeOffset BookedAt { get; set; }

    public string? Description { get; set; }
}
