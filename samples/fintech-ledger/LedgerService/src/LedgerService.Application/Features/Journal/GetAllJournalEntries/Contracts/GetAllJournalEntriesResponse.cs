namespace LedgerService.Application.Features.Journal.GetAllJournalEntries.Contracts;

public sealed record GetAllJournalEntriesResponse(Guid Id, string Reference, DateTimeOffset BookedAt, string? Description);
