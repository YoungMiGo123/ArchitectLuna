namespace LedgerService.Application.Features.Accounts.CreateLedgerAccount;

public sealed record CreateLedgerAccountCommand(string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
