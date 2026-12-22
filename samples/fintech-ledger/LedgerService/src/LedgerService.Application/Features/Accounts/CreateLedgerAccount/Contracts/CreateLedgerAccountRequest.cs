namespace LedgerService.Application.Features.Accounts.CreateLedgerAccount.Contracts;

public sealed record CreateLedgerAccountRequest(string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
