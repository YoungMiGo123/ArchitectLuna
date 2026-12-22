
using LedgerService.Application.Features.Accounts.GetAccountBalance.Contracts;


namespace LedgerService.Application.Features.Accounts.GetAccountBalance;

public static class GetAccountBalanceMappings
{


    public static GetAccountBalanceResponse ToResponse(this GetAccountBalanceResult result) =>
        new(result.AccountId, result.AsOf);

}
