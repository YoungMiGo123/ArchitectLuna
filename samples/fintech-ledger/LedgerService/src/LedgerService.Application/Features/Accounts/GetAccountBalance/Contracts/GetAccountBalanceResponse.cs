namespace LedgerService.Application.Features.Accounts.GetAccountBalance.Contracts;

public sealed record GetAccountBalanceResponse(Guid AccountId, DateOnly? AsOf);
