
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Accounts.DeleteLedgerAccount;

public static class DeleteLedgerAccountHandler
{
    public static async Task<Result<DeleteLedgerAccountResult>> Handle(DeleteLedgerAccountCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<LedgerAccount>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteLedgerAccountResult>.Failure(Error.NotFound($"LedgerAccount '{message.Id}' was not found."));
        }

        session.Delete<LedgerAccount>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeleteLedgerAccountResult>.Success(new DeleteLedgerAccountResult(message.Id));
        // </architect:region>
    }
}
