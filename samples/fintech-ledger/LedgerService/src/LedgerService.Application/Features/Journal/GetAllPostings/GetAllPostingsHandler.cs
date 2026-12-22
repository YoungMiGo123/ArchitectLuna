
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.GetAllPostings;

public static class GetAllPostingsHandler
{
    public static async Task<Result<PagedResult<GetAllPostingsResult>>> Handle(GetAllPostingsQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<Posting>().CountAsync(cancellationToken);
        var entities = await session.Query<Posting>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllPostingsResult(entity.Id, entity.JournalEntryId, entity.AccountId, entity.DebitCents, entity.CreditCents)).ToList();
        return Result<PagedResult<GetAllPostingsResult>>.Success(new PagedResult<GetAllPostingsResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
