
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Accounts.CreateLedgerAccount;

public static class CreateLedgerAccountHandler
{
    public static async Task<Result<CreateLedgerAccountResult>> Handle(CreateLedgerAccountCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new LedgerAccount
        {
            Id = Guid.NewGuid(),
            AccountNumber = message.AccountNumber,
            Name = message.Name,
            Currency = message.Currency,
            Type = message.Type,
            IsClosed = message.IsClosed,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreateLedgerAccountResult>.Success(new CreateLedgerAccountResult(entity.Id));
        // </architect:region>
    }
}
