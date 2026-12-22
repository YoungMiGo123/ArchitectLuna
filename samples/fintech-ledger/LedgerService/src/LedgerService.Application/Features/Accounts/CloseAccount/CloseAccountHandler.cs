
using LedgerService.Application.Common.Results;


namespace LedgerService.Application.Features.Accounts.CloseAccount;

public static class CloseAccountHandler
{
    public static async Task<Result<CloseAccountResult>> Handle(CloseAccountCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
