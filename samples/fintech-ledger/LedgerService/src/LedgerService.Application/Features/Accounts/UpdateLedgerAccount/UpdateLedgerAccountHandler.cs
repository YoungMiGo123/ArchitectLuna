
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Accounts.UpdateLedgerAccount;

public static class UpdateLedgerAccountHandler
{
    public static async Task<Result<UpdateLedgerAccountResult>> Handle(UpdateLedgerAccountCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<LedgerAccount>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateLedgerAccountResult>.Failure(Error.NotFound($"LedgerAccount '{message.Id}' was not found."));
        }

        entity.AccountNumber = message.AccountNumber;
        entity.Name = message.Name;
        entity.Currency = message.Currency;
        entity.Type = message.Type;
        entity.IsClosed = message.IsClosed;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdateLedgerAccountResult>.Success(new UpdateLedgerAccountResult(entity.Id));
        // </architect:region>
    }
}
