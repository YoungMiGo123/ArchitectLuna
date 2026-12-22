namespace LedgerService.Application.Features.Journal.GetJournalEntryById;

public sealed record GetJournalEntryByIdResult(Guid Id, string Reference, DateTimeOffset BookedAt, string? Description);
