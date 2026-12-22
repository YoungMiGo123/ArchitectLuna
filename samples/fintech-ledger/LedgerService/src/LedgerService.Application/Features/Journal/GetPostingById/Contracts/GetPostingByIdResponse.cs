namespace LedgerService.Application.Features.Journal.GetPostingById.Contracts;

public sealed record GetPostingByIdResponse(Guid Id, Guid JournalEntryId, Guid AccountId, long DebitCents, long CreditCents);
