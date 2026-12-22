namespace LedgerService.Application.Features.Accounts.GetLedgerAccountById;

public sealed record GetLedgerAccountByIdResult(Guid Id, string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
