namespace LedgerService.Application.Features.Journal.CreatePosting;

public sealed record CreatePostingCommand(Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
