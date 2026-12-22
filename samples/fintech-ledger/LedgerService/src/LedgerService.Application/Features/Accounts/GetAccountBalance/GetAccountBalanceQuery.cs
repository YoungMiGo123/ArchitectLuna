namespace LedgerService.Application.Features.Accounts.GetAccountBalance;

public sealed record GetAccountBalanceQuery(Guid AccountId, DateOnly? AsOf);
