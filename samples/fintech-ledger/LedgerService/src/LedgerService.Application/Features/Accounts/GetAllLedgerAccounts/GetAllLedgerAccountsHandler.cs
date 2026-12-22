
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;

public static class GetAllLedgerAccountsHandler
{
    public static async Task<Result<PagedResult<GetAllLedgerAccountsResult>>> Handle(GetAllLedgerAccountsQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<LedgerAccount>().CountAsync(cancellationToken);
        var entities = await session.Query<LedgerAccount>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllLedgerAccountsResult(entity.Id, entity.AccountNumber, entity.Name, entity.Currency, entity.Type, entity.IsClosed)).ToList();
        return Result<PagedResult<GetAllLedgerAccountsResult>>.Success(new PagedResult<GetAllLedgerAccountsResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
