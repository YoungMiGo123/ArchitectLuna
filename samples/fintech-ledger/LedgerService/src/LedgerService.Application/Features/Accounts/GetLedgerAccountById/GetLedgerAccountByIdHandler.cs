
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Accounts.GetLedgerAccountById;

public static class GetLedgerAccountByIdHandler
{
    public static async Task<Result<GetLedgerAccountByIdResult>> Handle(GetLedgerAccountByIdQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<LedgerAccount>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetLedgerAccountByIdResult>.Failure(Error.NotFound($"LedgerAccount '{message.Id}' was not found."));
        }

        return Result<GetLedgerAccountByIdResult>.Success(new GetLedgerAccountByIdResult(entity.Id, entity.AccountNumber, entity.Name, entity.Currency, entity.Type, entity.IsClosed));
        // </architect:region>
    }
}
