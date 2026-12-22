namespace LedgerService.Application.Features.Accounts.GetLedgerAccountById.Contracts;

public sealed record GetLedgerAccountByIdResponse(Guid Id, string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
