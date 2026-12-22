namespace LedgerService.Application.Features.Journal.UpdateJournalEntry;

public sealed record UpdateJournalEntryCommand(Guid Id, string Reference, DateTimeOffset BookedAt, string? Description);
