namespace LedgerService.Application.Features.Journal.UpdateJournalEntry.Contracts;

public sealed record UpdateJournalEntryRequest(string Reference, DateTimeOffset BookedAt, string? Description);
