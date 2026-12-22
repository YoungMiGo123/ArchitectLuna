namespace LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;

public sealed record GetAllLedgerAccountsResult(Guid Id, string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
