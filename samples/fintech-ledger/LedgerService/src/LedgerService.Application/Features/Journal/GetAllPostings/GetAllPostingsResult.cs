namespace LedgerService.Application.Features.Journal.GetAllPostings;

public sealed record GetAllPostingsResult(Guid Id, Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
