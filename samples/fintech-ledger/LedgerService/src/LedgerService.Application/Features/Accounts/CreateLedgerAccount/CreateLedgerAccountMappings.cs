
using LedgerService.Application.Features.Accounts.CreateLedgerAccount.Contracts;


namespace LedgerService.Application.Features.Accounts.CreateLedgerAccount;

public static class CreateLedgerAccountMappings
{

    public static CreateLedgerAccountCommand ToCommand(this CreateLedgerAccountRequest request) =>
        new(request.AccountNumber, request.Name, request.Currency, request.Type, request.IsClosed);



    public static CreateLedgerAccountResponse ToResponse(this CreateLedgerAccountResult result) =>
        new(result.Id);

}
