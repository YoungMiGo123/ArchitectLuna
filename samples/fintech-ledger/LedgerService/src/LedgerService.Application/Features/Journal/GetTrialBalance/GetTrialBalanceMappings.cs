
using LedgerService.Application.Features.Journal.GetTrialBalance.Contracts;


namespace LedgerService.Application.Features.Journal.GetTrialBalance;

public static class GetTrialBalanceMappings
{


    public static GetTrialBalanceResponse ToResponse(this GetTrialBalanceResult result) =>
        new(result.AsOf);

}
