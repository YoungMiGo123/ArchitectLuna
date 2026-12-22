namespace LedgerService.Application.Features.Accounts.GetAccountBalance;

public sealed record GetAccountBalanceResult(Guid AccountId, DateOnly? AsOf);
