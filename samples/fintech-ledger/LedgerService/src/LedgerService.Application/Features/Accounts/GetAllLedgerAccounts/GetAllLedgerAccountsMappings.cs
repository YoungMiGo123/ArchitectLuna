
using LedgerService.Application.Features.Accounts.GetAllLedgerAccounts.Contracts;


namespace LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;

public static class GetAllLedgerAccountsMappings
{


    public static GetAllLedgerAccountsResponse ToResponse(this GetAllLedgerAccountsResult result) =>
        new(result.Id, result.AccountNumber, result.Name, result.Currency, result.Type, result.IsClosed);

}
