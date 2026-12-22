namespace LedgerService.Application.Features.Journal.UpdatePosting;

public sealed record UpdatePostingCommand(Guid Id, Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
