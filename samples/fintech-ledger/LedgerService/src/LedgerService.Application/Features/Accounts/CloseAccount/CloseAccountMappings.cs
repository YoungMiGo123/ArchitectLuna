
using LedgerService.Application.Features.Accounts.CloseAccount.Contracts;


namespace LedgerService.Application.Features.Accounts.CloseAccount;

public static class CloseAccountMappings
{

    public static CloseAccountCommand ToCommand(this CloseAccountRequest request, Guid id) =>
        new(id, request.ClosedBy);



    public static CloseAccountResponse ToResponse(this CloseAccountResult result) =>
        new(result.Id);

}
