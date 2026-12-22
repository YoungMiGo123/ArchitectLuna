namespace LedgerService.Application.Features.Journal.GetAllPostings.Contracts;

public sealed record GetAllPostingsResponse(Guid Id, Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
