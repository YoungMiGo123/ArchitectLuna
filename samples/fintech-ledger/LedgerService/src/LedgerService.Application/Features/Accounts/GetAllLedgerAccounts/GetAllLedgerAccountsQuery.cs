namespace LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;

public sealed record GetAllLedgerAccountsQuery(int Page = 1, int PageSize = 20);
