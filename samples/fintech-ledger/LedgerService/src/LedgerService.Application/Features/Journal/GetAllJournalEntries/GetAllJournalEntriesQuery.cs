namespace LedgerService.Application.Features.Journal.GetAllJournalEntries;

public sealed record GetAllJournalEntriesQuery(int Page = 1, int PageSize = 20);
