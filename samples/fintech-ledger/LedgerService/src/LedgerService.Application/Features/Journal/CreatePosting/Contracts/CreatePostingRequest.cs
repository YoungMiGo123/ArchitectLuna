namespace LedgerService.Application.Features.Journal.CreatePosting.Contracts;

public sealed record CreatePostingRequest(Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
