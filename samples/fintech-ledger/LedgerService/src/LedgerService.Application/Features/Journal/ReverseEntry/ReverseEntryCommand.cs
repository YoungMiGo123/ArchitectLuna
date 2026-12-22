namespace LedgerService.Application.Features.Journal.ReverseEntry;

public sealed record ReverseEntryCommand(Guid Id, string Reason);
