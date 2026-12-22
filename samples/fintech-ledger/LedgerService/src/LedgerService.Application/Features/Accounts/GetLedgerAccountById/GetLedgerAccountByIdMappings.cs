
using LedgerService.Application.Features.Accounts.GetLedgerAccountById.Contracts;


namespace LedgerService.Application.Features.Accounts.GetLedgerAccountById;

public static class GetLedgerAccountByIdMappings
{


    public static GetLedgerAccountByIdResponse ToResponse(this GetLedgerAccountByIdResult result) =>
        new(result.Id, result.AccountNumber, result.Name, result.Currency, result.Type, result.IsClosed);

}
