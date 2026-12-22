namespace LedgerService.Application.Features.Accounts.GetAllLedgerAccounts.Contracts;

public sealed record GetAllLedgerAccountsResponse(Guid Id, string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
