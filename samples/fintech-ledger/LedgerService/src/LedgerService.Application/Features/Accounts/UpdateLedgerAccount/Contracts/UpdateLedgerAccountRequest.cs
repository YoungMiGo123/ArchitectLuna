namespace LedgerService.Application.Features.Accounts.UpdateLedgerAccount.Contracts;

public sealed record UpdateLedgerAccountRequest(string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
