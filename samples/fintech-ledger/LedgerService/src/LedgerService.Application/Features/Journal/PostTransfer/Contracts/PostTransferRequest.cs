namespace LedgerService.Application.Features.Journal.PostTransfer.Contracts;

public sealed record PostTransferRequest(Guid FromAccountId, Guid ToAccountId, long AmountCents, string Currency, string Reference);
