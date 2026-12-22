namespace LedgerService.Application.Features.Journal.CreateJournalEntry.Contracts;

public sealed record CreateJournalEntryRequest(string Reference, DateTimeOffset BookedAt, string? Description);
