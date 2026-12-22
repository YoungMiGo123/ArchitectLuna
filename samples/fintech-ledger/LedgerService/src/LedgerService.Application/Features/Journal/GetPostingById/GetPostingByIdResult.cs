namespace LedgerService.Application.Features.Journal.GetPostingById;

public sealed record GetPostingByIdResult(Guid Id, Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
