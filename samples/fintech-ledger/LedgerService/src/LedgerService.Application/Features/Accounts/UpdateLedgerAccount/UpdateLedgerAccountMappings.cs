
using LedgerService.Application.Features.Accounts.UpdateLedgerAccount.Contracts;


namespace LedgerService.Application.Features.Accounts.UpdateLedgerAccount;

public static class UpdateLedgerAccountMappings
{

    public static UpdateLedgerAccountCommand ToCommand(this UpdateLedgerAccountRequest request, Guid id) =>
        new(id, request.AccountNumber, request.Name, request.Currency, request.Type, request.IsClosed);



    public static UpdateLedgerAccountResponse ToResponse(this UpdateLedgerAccountResult result) =>
        new(result.Id);

}
