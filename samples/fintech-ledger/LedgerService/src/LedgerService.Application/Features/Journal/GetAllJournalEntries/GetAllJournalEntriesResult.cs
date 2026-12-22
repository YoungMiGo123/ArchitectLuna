namespace LedgerService.Application.Features.Journal.GetAllJournalEntries;

public sealed record GetAllJournalEntriesResult(Guid Id, string Reference, DateTimeOffset BookedAt, string? Description);
