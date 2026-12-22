namespace LedgerService.Application.Features.Journal.CreateJournalEntry;

public sealed record CreateJournalEntryCommand(string Reference, DateTimeOffset BookedAt, string? Description);
