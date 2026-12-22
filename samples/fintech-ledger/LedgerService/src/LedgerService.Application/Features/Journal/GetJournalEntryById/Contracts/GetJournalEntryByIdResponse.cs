namespace LedgerService.Application.Features.Journal.GetJournalEntryById.Contracts;

public sealed record GetJournalEntryByIdResponse(Guid Id, string Reference, DateTimeOffset BookedAt, string? Description);
