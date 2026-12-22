using LedgerService.Domain.Common;

namespace LedgerService.Domain.Documents;

public sealed class Posting : BaseEntity
{
    public Guid JournalEntryId { get; set; }

    public Guid AccountId { get; set; }

    public long DebitCents { get; set; }

    public long CreditCents { get; set; }
}
