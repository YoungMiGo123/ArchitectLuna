namespace LedgerService.Application.Features.Journal.UpdatePosting.Contracts;

public sealed record UpdatePostingRequest(Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
