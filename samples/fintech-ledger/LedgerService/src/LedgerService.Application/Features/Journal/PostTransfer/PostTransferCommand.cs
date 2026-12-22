namespace LedgerService.Application.Features.Journal.PostTransfer;

public sealed record PostTransferCommand(Guid FromAccountId, Guid ToAccountId, long AmountCents, string Currency, string Reference);
